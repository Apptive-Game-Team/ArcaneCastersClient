mergeInto(LibraryManager.library, {
  ConnectQueueLengthEventStream: function (objectNamePtr, urlPtr, tokenPtr) {
    var objectName = UTF8ToString(objectNamePtr);
    var url = UTF8ToString(urlPtr);
    var token = UTF8ToString(tokenPtr);
    var controller = new AbortController();
    window.wordOnlineQueueLengthController = controller;

    function closed(status) {
      if (!controller.signal.aborted) {
        SendMessage(objectName, "OnQueueLengthClosed", String(status));
      }
    }

    fetch(url, {
      headers: {
        "Accept": "text/event-stream",
        "Authorization": "Bearer " + token,
        "X-Game-Start-Protocol": "1"
      },
      signal: controller.signal
    }).then(function (response) {
      if (!response.ok) return closed(response.status);
      if (!response.body || !/^text\/event-stream(?:;|$)/i.test(response.headers.get("Content-Type") || "")) {
        return closed(415);
      }
      var reader = response.body.getReader();
      var decoder = new TextDecoder();

      function read() {
        reader.read().then(function (result) {
          if (controller.signal.aborted) return;
          if (result.done) return closed(0);
          var chunk = decoder.decode(result.value, { stream: true });
          if (chunk) SendMessage(objectName, "OnQueueLengthChunk", chunk);
          read();
        }).catch(function () { closed(0); });
      }
      read();
    }).catch(function () { closed(0); });
  },

  DisconnectQueueLengthEventStream: function () {
    var controller = window.wordOnlineQueueLengthController;
    if (controller) controller.abort();
    window.wordOnlineQueueLengthController = null;
  }
});
