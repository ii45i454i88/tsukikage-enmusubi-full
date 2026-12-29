mergeInto(LibraryManager.library, {
  TsukiTtsSpeak: function (whoPtr, textPtr, emoPtr) {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.speak) {
      try {
        window.TsukiTTS.speak(UTF8ToString(whoPtr), UTF8ToString(textPtr), UTF8ToString(emoPtr));
      } catch (e) { }
    }
  },
  TsukiTtsStop: function () {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.stop) {
      try { window.TsukiTTS.stop(); } catch (e) { }
    }
  },
  TsukiTtsSetVolume: function (v) {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.setVolume) {
      try { window.TsukiTTS.setVolume(Number(v)); } catch (e) { }
    }
  },
  TsukiTtsSetRoleVoice: function (whoPtr, idPtr) {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.setRoleVoice) {
      try { window.TsukiTTS.setRoleVoice(UTF8ToString(whoPtr), UTF8ToString(idPtr)); } catch (e) { }
    }
  },
  TsukiTtsSetEngine: function (enginePtr) {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.setEngine) {
      try { window.TsukiTTS.setEngine(UTF8ToString(enginePtr) || 'edge'); } catch (e) { }
    }
  },
  TsukiTtsSetCloud: function (urlPtr, keyPtr, modelPtr, fmtPtr, shioPtr, youPtr, xiPtr, narrPtr, otherPtr, providerPtr, appIdPtr) {
    if (typeof window !== 'undefined' && window.TsukiTTS && window.TsukiTTS.setCloudConfig) {
      try {
        window.TsukiTTS.setCloudConfig({
          url: UTF8ToString(urlPtr), key: UTF8ToString(keyPtr), model: UTF8ToString(modelPtr),
          format: UTF8ToString(fmtPtr),
          provider: (providerPtr ? UTF8ToString(providerPtr) : '') || 'openai',
          appId: appIdPtr ? UTF8ToString(appIdPtr) : '',
          voices: {
            '小穗': UTF8ToString(shioPtr), '悠': UTF8ToString(youPtr), '小汐': UTF8ToString(xiPtr),
            '旁白': UTF8ToString(narrPtr), '*': UTF8ToString(otherPtr)
          }
        });
      } catch (e) { }
    }
  }
});