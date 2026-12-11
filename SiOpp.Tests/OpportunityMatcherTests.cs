using SiOpp.Core.Matching;
using SiOpp.Core.Models;

namespace SiOpp.Tests;

/// <summary>Verifies the scoring rules and top-three ranking.</summary>
public class OpportunityMatcherTests
{
    private readonly OpportunityMatcher _matcher = new();
    private readonly MatchWeights _weights = new();

    private static CandidateProfile Profile(string language = "C#", string type = "Back-End", string subType = "API Development") => new()
    {
        PreferredProgrammingLanguage = language,
        PreferredProjectType = type,
        PreferredProjectSubType = subType
    };

    private static Opportunity Opp(string name, string language = "C#", string type = "Back-End", string subType = "API Development") => new()
    {
        OppName = name,
        PreferredLanguage = language,
        Type = type,
        SubType = subType,
        Description = "Test"
    };

    [Fact]
    public void ExactMatch_ScoresOneHundred()
    {
        var match = _matcher.Score(Profile(), Opp("Exact"), _weights);

        Assert.Equal(100, match.Score);
    }

    [Fact]
    public void NothingInCommon_ScoresZero()
    {
        var match = _matcher.Score(Profile(), Opp("Different", "Swift", "Front-End", "Mobile Application"), _weights);

        Assert.Equal(0, match.Score);
    }

    [Fact]
    public void RelatedLanguage_GetsHalfCredit()
    {
        var match = _matcher.Score(Profile(language: "Java"), Opp("Related"), _weights);

        Assert.Equal(0.5, match.LanguageScore);
        Assert.Contains("closely related", match.Reasons[0]);
    }

    [Fact]
    public void FullStackCandidate_PartlyMatchesBackEndProject()
    {
        var match = _matcher.Score(Profile(type: "Full-Stack"), Opp("Back end"), _weights);

        Assert.Equal(0.5, match.ProjectTypeScore);
    }

    [Fact]
    public void FrontEndAndBackEnd_DoNotMatch()
    {
        var match = _matcher.Score(Profile(type: "Front-End"), Opp("Back end"), _weights);

        Assert.Equal(0.0, match.ProjectTypeScore);
    }

    [Fact]
    public void WeightedScore_IsCalculatedCorrectly()
    {
        // Language exact (1 x 40) + type partial (0.5 x 35) + sub-type miss (0 x 25) = 57.5 of 100 -> 58.
        var match = _matcher.Score(Profile(type: "Full-Stack", subType: "Web Application"), Opp("Mixed"), _weights);

        Assert.Equal(58, match.Score);
    }

    [Fact]
    public void TopMatches_ReturnsThreeBestInOrder()
    {
        var opportunities = new[]
        {
            Opp("Weak", "Swift", "Front-End", "Mobile Application"),
            Opp("Best"),
            Opp("Good", subType: "Web Application"),
            Opp("Okay", language: "Python"),
            Opp("Related", language: "Java")
        };

        var top = _matcher.TopMatches(Profile(), opportunities, _weights);

        Assert.Equal(new[] { "Best", "Related", "Good" }, top.Select(m => m.Opportunity.OppName));
    }

    [Fact]
    public void TopMatches_WithFewerThanThree_ReturnsAllAvailable()
    {
        var top = _matcher.TopMatches(Profile(), new[] { Opp("Only one") }, _weights);

        Assert.Single(top);
    }

    [Fact]
    public void Ties_AreBrokenAlphabetically()
    {
        var top = _matcher.TopMatches(Profile(), new[] { Opp("Zulu"), Opp("Alpha"), Opp("Mike") }, _weights);

        Assert.Equal(new[] { "Alpha", "Mike", "Zulu" }, top.Select(m => m.Opportunity.OppName));
    }

    [Fact]
    public void ZeroWeights_Throw()
    {
        var weights = new MatchWeights { Language = 0, ProjectType = 0, SubType = 0 };

        Assert.Throws<ArgumentException>(() => _matcher.Score(Profile(), Opp("Any"), weights));
    }

    [Fact]
    public void NegativeWeight_Throws()
    {
        var weights = new MatchWeights { Language = -1 };

        Assert.Throws<ArgumentException>(() => _matcher.Score(Profile(), Opp("Any"), weights));
    }
}
