import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StorypointDto } from '../../api/exploration-api-types';

// The storypoints of one keypoint. The page keeps which section is open, because only one can be
// open in the whole list of keypoints.
@Component({
  imports: [RouterLink],
  selector: 'app-storypoint-list',
  styleUrl: './storypoint-list.scss',
  templateUrl: './storypoint-list.html',
})
export class StorypointList {
  readonly storypoints = input.required<StorypointDto[]>();
  readonly tourId = input.required<string>();
  readonly keypointName = input.required<string>();
  // The storypoints of an archived tour are shown without buttons.
  readonly editable = input.required<boolean>();
  // Nothing is removed from a published tour that has buyers.
  readonly removable = input.required<boolean>();
  // The storypoint whose removal waits for a confirmation.
  readonly inRemoval = input.required<string | null>();
  readonly pending = input(false);

  readonly removalRequested = output<StorypointDto>();
  readonly remove = output<StorypointDto>();
  readonly cancelled = output<void>();
}
