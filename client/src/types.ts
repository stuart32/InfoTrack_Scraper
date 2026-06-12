export interface Branch {
  branchKey: string;
  firmKey: string;
  source: string;
  sources: string[];
  location: string;
  address: string;
  postcode: string | null;
  phone: string | null;
  rating: number | null;
  reviewCount: number | null;
  description: string | null;
}

export interface Firm {
  firmKey: string;
  name: string;
  website: string | null;
  firstSeenRunId: string;
  lastSeenRunId: string;
  branches: Branch[];
  sources: string[];
  isNew: boolean;
  branchCount: number;
  totalReviews: number;
  averageRating: number | null;
  leadScore: number;
  hasWebsite: boolean;
  isContactable: boolean;
}

export interface CityDensity {
  city: string;
  firmCount: number;
  mostReviewedFirm: string | null;
  mostReviewedCount: number;
}

export interface RatingBucket {
  label: string;
  count: number;
}

export interface SourceCount {
  source: string;
  firmCount: number;
}

export interface FirmRank {
  name: string;
  value: number;
}

export interface ProspectReport {
  totalFirms: number;
  newThisRun: number;
  contactableCount: number;
  multiSourceCount: number;
  cityDensity: CityDensity[];
  ratingDistribution: RatingBucket[];
  sourceBreakdown: SourceCount[];
  sourceCoverage: RatingBucket[];
  topByLeadScore: FirmRank[];
  topByReviews: FirmRank[];
  leadScoreDistribution: RatingBucket[];
  reviewsDistribution: RatingBucket[];
}

// One point in the firm-growth history trend (GET /api/solicitors/trend).
export interface RunTrendPoint {
  runId: string;
  date: string | null;
  cumulativeFirms: number;
  newFirms: number;
}

export interface ScrapeRunSegment {
  source: string;
  location: string;
  count: number;
}

export interface ScrapeRun {
  id: string;
  startedAt: string;
  completedAt: string | null;
  locations: string[];
  sources: string[];
  totalFound: number;
  segments: ScrapeRunSegment[];
}

export interface SolicitorQueryResult {
  run: ScrapeRun;
  firms: Firm[];
  report: ProspectReport;
}

export interface ScrapeResponse extends SolicitorQueryResult {
  wasUnchanged: boolean;
}
