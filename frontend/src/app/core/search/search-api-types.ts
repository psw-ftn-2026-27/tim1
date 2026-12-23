// Preslikava Search.Application/GlobalSearch/*Dto sa servera, jedan na jedan.

export interface SearchHitDto {
  id: string;
  type: string;
  title: string;
  subtitle: string | null;
}

export interface SearchGroupDto {
  group: string;
  hits: SearchHitDto[];
  totalCount: number;
}

export interface SearchResultDto {
  groups: SearchGroupDto[];
  suggestion: string | null;
}
