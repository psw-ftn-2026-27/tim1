// The generated icon of a user without a picture: a small landscape with a sky, a sun and two
// mountains. Everything is worked out from the user ID, so the same person has the same icon
// on every screen and nothing has to be stored.
export interface AvatarLandscape {
  sky: string;
  sun: string;
  sunX: number;
  sunY: number;
  backMountain: string;
  backMountainPoints: string;
  frontMountain: string;
  frontMountainPoints: string;
}

// The drawing is a 40 by 40 square; the component cuts it into a circle.
export function avatarLandscape(userId: string): AvatarLandscape {
  const skyHue = pick(userId, 'sky', 0, 359);
  const mountainHue = (skyHue + pick(userId, 'mountain', 90, 270)) % 360;
  const backPeakX = pick(userId, 'back-x', 22, 32);
  const backPeakY = pick(userId, 'back-y', 13, 19);
  const frontPeakX = pick(userId, 'front-x', 8, 18);
  const frontPeakY = pick(userId, 'front-y', 19, 25);

  return {
    sky: `hsl(${skyHue} 60% 74%)`,
    sun: `hsl(${pick(userId, 'sun', 28, 54)} 95% 62%)`,
    sunX: pick(userId, 'sun-x', 9, 21),
    sunY: pick(userId, 'sun-y', 8, 13),
    backMountain: `hsl(${mountainHue} 34% 46%)`,
    backMountainPoints: `${backPeakX - 22},40 ${backPeakX},${backPeakY} ${backPeakX + 22},40`,
    frontMountain: `hsl(${mountainHue} 42% 28%)`,
    frontMountainPoints: `${frontPeakX - 24},40 ${frontPeakX},${frontPeakY} ${frontPeakX + 24},40`,
  };
}

// A whole number from min to max. The same ID and trait always give the same number, and the
// trait name keeps the numbers of one user independent of each other.
function pick(userId: string, trait: string, min: number, max: number): number {
  let hash = 0;
  for (const character of `${trait}:${userId}`) {
    hash = (hash * 31 + character.charCodeAt(0)) % 1_000_003;
  }
  // Neighbouring IDs give neighbouring hashes; this step moves them apart, so their colours differ.
  hash = (hash * 8_417) % 1_000_003;
  return min + (hash % (max - min + 1));
}
