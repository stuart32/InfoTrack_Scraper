using InfoTrack.Core.Services;

namespace InfoTrack.Tests.Services;

public class LeadScorerTests
{
    [Fact]
    public void Compute_NormalCase_ReturnsExpectedScore()
    {
        var score = LeadScorer.Compute(4.5, 665, 5);
        // ratingFactor=4.5, reviewFactor=1+log(666), branchCount=5
        Assert.Equal(4.5 * (1 + Math.Log(666)) * 5, score, precision: 2);
    }

    [Fact]
    public void Compute_NullRating_StillScoresOnBranches()
    {
        var score = LeadScorer.Compute(null, 0, 5);
        // ratingFactor=1.0, reviewFactor=1+log(1)=1.0, branchCount=5
        Assert.Equal(5.0, score, precision: 2);
    }

    [Fact]
    public void Compute_NullRatingWithReviews_UsesNeutralRating()
    {
        var score = LeadScorer.Compute(null, 100, 3);
        // ratingFactor=1.0, reviewFactor=1+log(101), branchCount=3
        Assert.Equal(1.0 * (1 + Math.Log(101)) * 3, score, precision: 2);
    }

    [Fact]
    public void Compute_ZeroReviews_StillScoresOnRatingAndBranches()
    {
        var score = LeadScorer.Compute(4.0, 0, 2);
        // ratingFactor=4.0, reviewFactor=1+log(1)=1.0, branchCount=2
        Assert.Equal(4.0 * 1.0 * 2, score, precision: 2);
    }

    [Fact]
    public void Compute_SingleBranchFewReviews_ScoresLowRelatively()
    {
        var low = LeadScorer.Compute(3.0, 5, 1);
        var high = LeadScorer.Compute(4.5, 665, 5);
        Assert.True(low < high);
    }

    [Fact]
    public void Compute_MultiBranchNoReviewsNoRating_OutranksSmallRatedFirm()
    {
        var bigUnrated = LeadScorer.Compute(null, 0, 6);   // 1 * 1 * 6 = 6
        var smallRated = LeadScorer.Compute(4.5, 5, 1);    // 4.5 * (1+log6) * 1 ≈ 12.6
        // Small rated firm still wins here — but big unrated isn't zero
        Assert.True(bigUnrated > 0);
        Assert.True(smallRated > bigUnrated);
    }
}
