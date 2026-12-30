// The same limits the server checks (Shared.Infrastructure ImageProcessor). The client
// checks only size and type, and only for a faster answer; the server checks everything again.
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

// The value for the accept attribute of a file input.
export const ACCEPTED_IMAGE_TYPES = IMAGE_TYPES.join(',');

// Returns the message for the user, or null when the file may be sent.
export function checkImage(file: File): string | null {
  if (!IMAGE_TYPES.includes(file.type)) {
    return 'Only JPEG, PNG and WebP images are accepted.';
  }
  if (file.size > MAX_IMAGE_BYTES) {
    return 'The image is larger than 5 MB.';
  }
  return null;
}
