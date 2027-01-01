mergeInto(LibraryManager.library, {
    $BuyuFetch: { next: 1, requests: {} },

    BuyuFetchStart__deps: ['$BuyuFetch'],
    BuyuFetchStart: function (url, body, length, token, timeout) {
        var id = BuyuFetch.next++;
        var controller = new AbortController();
        var state = BuyuFetch.requests[id] = { controller: controller, chunks: [], size: 0, status: 0 };
        var timer = setTimeout(function () {
            state.status = -2;
            controller.abort();
        }, timeout * 1000);
        var options = { signal: controller.signal, headers: {} };
        if (length >= 0) {
            options.method = 'POST';
            options.headers['Content-Type'] = 'application/json';
            // The managed array can move or be released as soon as this call returns.
            options.body = HEAPU8.slice(body, body + length);
        }
        if (token) {
            var auth = UTF8ToString(token);
            if (auth) options.headers['Authorization'] = 'Bearer ' + auth;
        }
        var address = UTF8ToString(url);
        // Keep response bytes outside the moving Wasm heap until C# allocates the destination.
        (async function () {
            try {
                var response = await fetch(address, options);
                if (!response.ok) {
                    state.status = response.status || -1;
                    controller.abort();
                    return;
                }
                if (response.body) {
                    var reader = response.body.getReader();
                    for (;;) {
                        var chunk = await reader.read();
                        if (chunk.done) break;
                        state.chunks.push(chunk.value);
                        state.size += chunk.value.length;
                    }
                } else {
                    var data = new Uint8Array(await response.arrayBuffer());
                    state.chunks.push(data);
                    state.size = data.length;
                }
                if (!state.status) state.status = response.status;
            } catch (_) {
                if (!state.status) state.status = -1;
            } finally {
                clearTimeout(timer);
            }
        })();
        return id;
    },
    BuyuFetchPoll__deps: ['$BuyuFetch'],
    BuyuFetchPoll: function (id) { return BuyuFetch.requests[id].status; },
    BuyuFetchSize__deps: ['$BuyuFetch'],
    BuyuFetchSize: function (id) { return BuyuFetch.requests[id].size; },
    BuyuFetchCopy__deps: ['$BuyuFetch'],
    BuyuFetchCopy: function (id, dest) {
        BuyuFetch.requests[id].chunks.forEach(function (chunk) {
            HEAPU8.set(chunk, dest);
            dest += chunk.length;
        });
    },
    BuyuFetchRelease__deps: ['$BuyuFetch'],
    BuyuFetchRelease: function (id) {
        var request = BuyuFetch.requests[id];
        if (!request.status) request.controller.abort();
        delete BuyuFetch.requests[id];
    }
});
