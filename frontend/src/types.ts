// Mirrors the JSON contracts returned by the InfoTrack API (camelCase).

export interface Rating {
  stars: number;
  reviewCount: number;
}

export interface Solicitor {
  name: string;
  location: string;
  /** Every location this firm covers, when listings have been merged into one firm. */
  locations: string[];
  address: string | null;
  phoneNumber: string | null;
  website: string | null;
  profilePath: string | null;
  description: string | null;
  rating: Rating | null;
  qualityMarks: string[];
}

export interface RankedSolicitor {
  rank: number;
  name: string;
  location: string;
  rating: number | null;
  reviewCount: number;
}

export interface LocationInsight {
  location: string;
  count: number;
  averageRating: number | null;
  totalReviews: number;
  topRated: RankedSolicitor | null;
}

export interface QualityMarkStat {
  mark: string;
  count: number;
  percentage: number;
}

export interface SolicitorReport {
  generatedAt: string;
  locationsSearched: number;
  totalSolicitors: number;
  averageRating: number | null;
  byLocation: LocationInsight[];
  topRated: RankedSolicitor[];
  mostReviewed: RankedSolicitor[];
  qualityMarks: QualityMarkStat[];
  newSinceLastRun: Solicitor[];
}

export interface SolicitorSearchResult {
  report: SolicitorReport;
  solicitors: Solicitor[];
}

export interface SemanticMatch {
  solicitor: Solicitor;
  score: number;
}

export interface SemanticSearchParams {
  query: string;
  location?: string;
  minRating?: number;
  maxRating?: number;
  limit?: number;
}

export interface SemanticSearchResponse {
  matches: SemanticMatch[];
  usedVectorSearch: boolean;
}

export interface NewSolicitorAlert {
  detectedAt: string;
  newSolicitors: Solicitor[];
}
