using FluentAssertions;
using Videx.Domain.Common;
using Xunit;

namespace Videx.Domain.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Result_Success_IsSuccessIsTrue()
    {
        var result = Result<string>.Success("value");
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("value");
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Result_Failure_IsSuccessIsFalse()
    {
        var result = Result<string>.Failure("error");
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("error");
        result.Value.Should().BeNull();
    }

    [Fact]
    public void PagedResult_TotalPages_CalculatedCorrectly()
    {
        var paged = PagedResult<string>.Create(new List<string>(), 25, 1, 10);
        paged.TotalPages.Should().Be(3);
        paged.HasNextPage.Should().BeTrue();
        paged.HasPreviousPage.Should().BeFalse();
    }
}
