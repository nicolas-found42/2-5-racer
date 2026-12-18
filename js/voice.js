'use strict';
// Voice pack metadata and loading. The MP3 data and clip timings are loaded
// from data/ files at runtime instead of being embedded as base64 in JS.

export let VOICE_PACK = null;

// Load voice data asynchronously
export async function loadVoicePack() {
  try {
    const [metaResp, mp3Resp] = await Promise.all([
      fetch('data/voice_meta.json'),
      fetch('data/voice.mp3.b64'),
    ]);
    const meta = await metaResp.json();
    const mp3b64 = await mp3Resp.text();
    VOICE_PACK = {
      clips: meta.clips,
      words: meta.words,
      mp3: mp3b64.trim(),
    };
    return VOICE_PACK;
  } catch (e) {
    console.warn('Failed to load voice pack:', e);
    return null;
  }
}
