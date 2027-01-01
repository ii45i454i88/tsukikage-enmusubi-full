mergeInto(LibraryManager.library, {
  // 把 UTF-8 文本复制到浏览器剪贴板。
  // 优先使用异步 Clipboard API（需要 https / localhost 安全上下文），
  // 被浏览器拒绝或处于普通 http 局域网地址时，退回到隐藏 textarea + execCommand('copy')。
  // 结果通过 SendMessage 回传 GameApp.OnWebClipboardResult("1"/"0")。
  JMM_CopyToClipboard: function (textPtr) {
    var text = UTF8ToString(textPtr);
    var settled = false;
    function finish(ok) {
      if (settled) return;
      settled = true;
      try {
        if (window.__unityInstance && window.__unityInstance.SendMessage) {
          window.__unityInstance.SendMessage("GameApp", "OnWebClipboardResult", ok ? "1" : "0");
        }
      } catch (e) { }
    }
    function legacyCopy() {
      try {
        var ta = document.createElement("textarea");
        ta.value = text;
        ta.setAttribute("readonly", "");
        ta.style.position = "fixed";
        ta.style.left = "-9999px";
        ta.style.top = "0";
        ta.style.opacity = "0";
        document.body.appendChild(ta);
        ta.focus();
        ta.select();
        ta.setSelectionRange(0, text.length);
        var ok = false;
        try { ok = document.execCommand("copy"); } catch (e) { ok = false; }
        document.body.removeChild(ta);
        return ok;
      } catch (e) {
        return false;
      }
    }
    try {
      if (navigator.clipboard && navigator.clipboard.writeText && window.isSecureContext) {
        var p = navigator.clipboard.writeText(text);
        if (p && p.then) {
          p.then(function () { finish(true); }, function () { finish(legacyCopy()); });
        } else {
          finish(true);
        }
        // 个别浏览器环境里 Clipboard Promise 可能一直不返回：超时后走兜底，避免界面停在“正在复制成绩单…”。
        setTimeout(function () { if (!settled) finish(legacyCopy()); }, 1200);
      } else {
        finish(legacyCopy());
      }
    } catch (e) {
      finish(legacyCopy());
    }
  }
});