// The image provider rejects the skill's default application/octet-stream Blob.
// Preload only for this task's PNG edits; credentials/routing stay in the bundled skill.
const NativeBlob = globalThis.Blob;
globalThis.Blob = class extends NativeBlob {
  constructor(parts, options = {}) {
    const first = parts?.[0];
    const isPng = first instanceof Uint8Array && first.length >= 8 &&
      first[0] === 137 && first[1] === 80 && first[2] === 78 && first[3] === 71;
    super(parts, { ...options, type: options.type || (isPng ? 'image/png' : '') });
  }
};
