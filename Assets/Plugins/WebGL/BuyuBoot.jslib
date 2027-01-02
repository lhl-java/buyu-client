// Restore the staged lossless RGB image into Unity's bottom-up pixel buffer.
mergeInto(LibraryManager.library, {
    // The desktop player template fixes both dimensions. Switch them only after
    // Unity has committed the layout. Leave device and fullscreen sizing to Unity.
    BuyuFitViewport: function (portrait) {
        if (typeof document === "undefined") return;
        var box = document.querySelector(".unity-desktop #unity-fullscreen-container");
        if (!box) return;
        box.style.width = portrait ? "720px" : "1280px";
        box.style.height = portrait ? "1280px" : "720px";
        box.style.setProperty("--buyu-width", portrait ? "9" : "16");
        box.style.setProperty("--buyu-height", portrait ? "16" : "9");
    },
    // Decode BRG2 and BRG3 directly between two Unity-owned buffers. Only the 50
    // lookup tables and three rows of prediction history are allocated here.
    BuyuBootDecode: function (src, size, dst, w, h) {
        var end = src + size, bytes = w * h * 3;
        if (w !== 1920 || h !== 1080 || size < 25616 || src < 0 || dst < 0 ||
            end > HEAPU8.length || dst + bytes > HEAPU8.length ||
            (src < dst + bytes && dst < end)) return 0;
        var version = HEAPU8[src + 3];
        if (HEAPU8[src] !== 66 || HEAPU8[src+1] !== 82 || HEAPU8[src+2] !== 71 ||
            (version !== 50 && version !== 51)) return 0;
        // Slots repeat the same symbol range. Store the symbol in one byte
        // and keep its frequency and first slot only once per context.
        var lookup = new Uint8Array(50 * 4096);
        var ranges = new Uint32Array(50 * 256);
        var p = src + 12;
        for (var bin = 0; bin < 50; bin++) {
            var slot = 0;
            for (var sym = 0; sym < 256; sym++) {
                var f = HEAPU8[p++] | (HEAPU8[p++] << 8);
                if (slot + f > 4096) return 0;
                if (f) {
                    ranges[bin * 256 + sym] = (f << 12) | slot;
                    lookup.fill(sym, bin * 4096 + slot, bin * 4096 + slot + f);
                    slot += f;
                }
            }
            if (slot !== 4096) return 0;
        }
        var state = HEAPU8[p] | (HEAPU8[p+1] << 8) | (HEAPU8[p+2] << 16) | (HEAPU8[p+3] << 24);
        if (state < 8388608) return 0;
        p += 4;
        var stride = 3 * (w + 4);
        var values = new Int16Array(3 * stride), errors = new Uint8Array(3 * stride);
        for (var y = 0; y < h; y++) {
            var out = dst + (h - y - 1) * w * 3;
            var now = (y % 3) * stride + 6;
            var above = ((y + 2) % 3) * stride + 6;
            var older = ((y + 1) % 3) * stride + 6;
            for (var x = 0; x < w; x++, out += 3) {
                var green = 0, ge = 0;
                for (var c = 0; c < 3; c++, now++, above++, older++) {
                    var a = values[now-3], b = values[above], u = values[above-3];
                    var med = u >= Math.max(a,b) ? Math.min(a,b) : u <= Math.min(a,b) ? Math.max(a,b) : a + b - u;
                    var pred;
                    if (version === 50) {
                        pred = (5 * med + 10 * (a+b) - 5 * u +
                            2 * (values[above+3] - b - values[now-6] - values[older]) + 8) >> 4;
                    } else {
                        // Same three history rows. No per-pixel arrays or extra copies.
                        var r = values[above+3], l = values[now-6], t = values[older];
                        var ul = values[above-6], lu = values[older-3], ru = values[older+3];
                        var rr = values[above+6], corner = values[older-6];
                        var sum = c === 0
                            ? 30*med + 61*a + 42*b - 65*u + 3*r - 30*l - 31*t + 24*ul + 35*lu + ru + 2*rr - 8*corner
                            : c === 1
                                ? 15*med + 69*a + 31*b - 48*u + 18*r - 23*l - 13*t + 7*ul + 14*lu - 9*ru + 3*corner - 6*ge
                                : 16*med + 63*a + 30*b - 40*u + 17*r - 20*l - 15*t + 3*ul + 14*lu - 8*ru + rr + 3*corner - 11*ge;
                        pred = (sum + 32) >> 6;
                    }
                    var z = 3 * (errors[now-3] + errors[above]) + errors[above-3] + errors[above+3] +
                        errors[now-6] + errors[older] + errors[above+6] + errors[older-3] + 2 * Math.abs(ge);
                    var group = c ? c * 2 - (ge === 0 ? 1 : 0) : 0;
                    var ctx = group * 10 + Math.min(9, 31 - Math.clz32(z+1));
                    var low = state & 4095;
                    var word = lookup[ctx * 4096 + low];
                    var range = ranges[ctx * 256 + word];
                    state = (state >>> 12) * (range >>> 12) + low - (range & 4095);
                    while (state < 8388608) {
                        if (p >= end) return 0;
                        state = state * 256 + HEAPU8[p++];
                    }
                    var err = ((ge < 0 ? -word : word) << 24) >> 24;
                    var sample = (pred + err + green) & 255;
                    HEAPU8[out + (c === 0 ? 1 : c === 1 ? 0 : 2)] = sample;
                    values[now] = sample - green;
                    errors[now] = Math.abs(err);
                    if (!c) { green = sample; ge = err; }
                }
            }
        }
        return state === 8388608 && p === end ? 1 : 0;
    }
});
