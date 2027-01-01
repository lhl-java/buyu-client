// Lossless transport for the opaque WebGL splash. Decode directly into Unity's
// bottom-up RGB24 texture buffer. Each plane stores median-predicted differences.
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
    BuyuBootDecode: function (src, size, dst, w, h) {
        var pixels = w * h;
        if (size !== 12 + 3 * pixels || src + size > HEAPU8.length || dst + pixels * 3 > HEAPU8.length) return 0;
        var line = new Int16Array(w);
        var p = src + 12;
        for (var plane = 0; plane < 3; plane++) {
            var channel = plane === 0 ? 1 : plane === 1 ? 0 : 2;
            line.fill(0);
            for (var y = h - 1; y >= 0; y--) {
                var left = 0, corner = 0, row = dst + 3 * w * y;
                for (var x = 0; x < w; x++) {
                    var up = line[x], low = Math.min(left, up), high = Math.max(left, up);
                    var prediction = Math.min(high, Math.max(low, left + up - corner));
                    var green = plane === 0 ? 0 : HEAPU8[row + 1];
                    var value = (HEAPU8[p++] + prediction + green) & 255;
                    HEAPU8[row + channel] = value;
                    left = line[x] = value - green;
                    corner = up;
                    row += 3;
                }
            }
        }
        return 1;
    }
});
