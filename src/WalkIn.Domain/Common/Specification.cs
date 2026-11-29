using System.Linq.Expressions;

namespace WalkIn.Domain.Common;

/// <summary>
/// Specification pattern: a business rule ("open on 5 Dec", "matches '.NET Developer'")
/// packaged as an object, so it can be named, tested, reused and combined with
/// <see cref="And"/>, <see cref="Or"/> and <see cref="Not"/>.
///
/// The rule is stored as an <see cref="Expression"/> tree, not a plain delegate.
/// That lets EF Core translate the same rule into SQL WHERE clauses, while
/// <see cref="IsSatisfiedBy"/> runs it in memory on a single object.
/// The rule is written once and used in both places.
/// </summary>
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);

    public Specification<T> And(Specification<T> other) => new AndSpecification<T>(this, other);

    public Specification<T> Or(Specification<T> other) => new OrSpecification<T>(this, other);

    public Specification<T> Not() => new NotSpecification<T>(this);

    /// <summary>A specification every candidate satisfies; the neutral start for combining.</summary>
    public static Specification<T> All { get; } = new TrueSpecification<T>();
}

internal sealed class TrueSpecification<T> : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() => _ => true;
}

internal sealed class AndSpecification<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() =>
        ExpressionCombiner.Combine(left.ToExpression(), right.ToExpression(), Expression.AndAlso);
}

internal sealed class OrSpecification<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() =>
        ExpressionCombiner.Combine(left.ToExpression(), right.ToExpression(), Expression.OrElse);
}

internal sealed class NotSpecification<T>(Specification<T> inner) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var expression = inner.ToExpression();
        return Expression.Lambda<Func<T, bool>>(Expression.Not(expression.Body), expression.Parameters);
    }
}

/// <summary>
/// Joins two lambdas <c>x =&gt; A(x)</c> and <c>y =&gt; B(y)</c> into <c>x =&gt; A(x) op B(x)</c>.
/// The right side's parameter must be swapped for the left side's, otherwise the
/// combined tree has an unbound parameter and EF Core can't translate it.
/// </summary>
internal static class ExpressionCombiner
{
    public static Expression<Func<T, bool>> Combine<T>(
        Expression<Func<T, bool>> left,
        Expression<Func<T, bool>> right,
        Func<Expression, Expression, BinaryExpression> combine)
    {
        var parameter = left.Parameters[0];
        var rightBody = new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body);
        return Expression.Lambda<Func<T, bool>>(combine(left.Body, rightBody), parameter);
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
