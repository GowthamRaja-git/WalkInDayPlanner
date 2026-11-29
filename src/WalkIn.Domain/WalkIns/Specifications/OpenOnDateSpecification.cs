using System.Linq.Expressions;
using WalkIn.Domain.Common;

namespace WalkIn.Domain.WalkIns.Specifications;

/// <summary>A drive is open on a day when it is published and the day falls within its date range.</summary>
public sealed class OpenOnDateSpecification(DateOnly day) : Specification<WalkInDrive>
{
    public DateOnly Day { get; } = day;

    public override Expression<Func<WalkInDrive, bool>> ToExpression()
    {
        // Copy to a local so the expression captures a value, which EF Core sends as a SQL parameter.
        var day = Day;
        return drive => drive.Status == WalkInStatus.Published
                        && drive.Dates.From <= day
                        && drive.Dates.To >= day;
    }
}
