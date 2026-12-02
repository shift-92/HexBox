using System.Linq.Expressions;
using System.Reflection;

namespace Back.Db.Validation;

public sealed record TerminalMember(Type ClassType, PropertyInfo? Property)
{
    public bool IsWholeObject => Property is null;
    public override string ToString()
    {
        var type = Data.DataNameTypes.TryGetValue(ClassType, out var value) ? value : ClassType.Name;
        return Property is null ? $"Тип {type}" : $"Тип {type}, свойство {Property.Name}";
    }
}

/// <summary>
/// Обходит выражение и собирает используемы свойства
/// </summary>
public sealed class TerminalMemberVisitor : ExpressionVisitor
{
    private readonly List<TerminalMember> _result = [];
    private readonly HashSet<TerminalMember> _seen = [];
    private readonly Dictionary<ParameterExpression, int> _parameters = [];
    private readonly Func<Type, bool> _isObjectType;
    private bool _emit = true;

    private TerminalMemberVisitor(Func<Type, bool>? isObjectType)
    {
        _isObjectType = isObjectType ?? DefaultIsObjectType;
    }

    public static IReadOnlyList<TerminalMember> Collect(Expression expression, Func<Type, bool>? isObjectType = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var visitor = new TerminalMemberVisitor(isObjectType);
        visitor.Visit(expression);
        return [.. visitor._result];
    }

    private static bool DefaultIsObjectType(Type type) => type.IsClass && type != typeof(string) && !typeof(Delegate).IsAssignableFrom(type);

    private void Add(Type classType, PropertyInfo? property)
    {
        var item = new TerminalMember(classType, property);
        if (_seen.Add(item)) _result.Add(item);
    }

    private void Walk(Expression? expression, bool emit)
    {
        if (expression is null) return;
        var previous = _emit;
        _emit = emit;
        try
        {
            Visit(expression);
        }
        finally
        {
            _emit = previous;
        }
    }

    protected override Expression VisitLambda<T>(Expression<T> node)
    {
        foreach (var parameter in node.Parameters)
        {
            _parameters.TryGetValue(parameter, out var count);
            _parameters[parameter] = count + 1;
        }
        try
        {
            Walk(node.Body, _emit);
        }
        finally
        {
            foreach (var parameter in node.Parameters)
            {
                var count = _parameters[parameter];
                if (count == 1) _parameters.Remove(parameter);
                else _parameters[parameter] = count - 1;
            }
        }
        return node;
    }

    protected override Expression VisitParameter(ParameterExpression node)
    {
        if (_emit && _parameters.ContainsKey(node) && _isObjectType(node.Type)) Add(node.Type, property: null);
        return node;
    }

    protected override Expression VisitMember(MemberExpression node)
    {
        if (_emit && node.Member is PropertyInfo property && DependsOnLambdaParameter(node.Expression)) Add(property.DeclaringType ?? node.Expression!.Type, property);
        Walk(node.Expression, emit: false);
        return node;
    }

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        if (IsLinqMethod(node.Method))
        {
            VisitLinqCall(node);
            return node;
        }
        Walk(node.Object, emit: true);
        foreach (var argument in node.Arguments) Walk(argument, emit: true);
        return node;
    }

    private void VisitLinqCall(MethodCallExpression node)
    {
        var emitResult = _emit;
        var name = node.Method.Name;
        var projectsElements = name is nameof(Enumerable.Select) or nameof(Enumerable.SelectMany) or nameof(Enumerable.GroupBy) or nameof(Enumerable.Join) or nameof(Enumerable.GroupJoin) or nameof(Enumerable.Zip);
        for (var i = 0; i < node.Arguments.Count; i++)
        {
            var argument = node.Arguments[i];
            if (IsLambda(argument))
            {
                Walk(argument, emit: true);
                continue;
            }
            var isSource = IsSourceArgument(name, i, argument);
            if (isSource) Walk(argument, emit: emitResult && !projectsElements);
            else Walk(argument, emit: true);
        }
    }

    private static bool IsSourceArgument(string methodName, int index, Expression argument)
    {
        if (index == 0) return true;
        if (methodName is nameof(Enumerable.Join) or nameof(Enumerable.GroupJoin)) return index == 1;
        if (methodName == nameof(Enumerable.Zip)) return !IsLambda(argument) && typeof(System.Collections.IEnumerable).IsAssignableFrom(argument.Type);
        if (methodName is nameof(Enumerable.Concat) or nameof(Enumerable.Union) or nameof(Enumerable.Intersect) or nameof(Enumerable.Except) or nameof(Enumerable.SequenceEqual)) return index == 1;
        return false;
    }

    private static bool IsLinqMethod(MethodInfo method) => method.DeclaringType == typeof(Enumerable) || method.DeclaringType == typeof(Queryable);

    private static bool IsLambda(Expression expression)
    {
        while (expression is UnaryExpression { NodeType: ExpressionType.Quote } quote) expression = quote.Operand;
        return expression is LambdaExpression;
    }

    protected override Expression VisitNew(NewExpression node)
    {
        foreach (var argument in node.Arguments) Walk(argument, emit: true);
        return node;
    }

    protected override Expression VisitMemberInit(MemberInitExpression node)
    {
        Walk(node.NewExpression, emit: true);
        foreach (var binding in node.Bindings) VisitMemberBinding(binding);
        return node;
    }

    protected override MemberAssignment VisitMemberAssignment(MemberAssignment node)
    {
        Walk(node.Expression, emit: true);
        return node;
    }

    protected override Expression VisitConditional(ConditionalExpression node)
    {
        var emitResult = _emit;
        Walk(node.Test, emit: true);
        Walk(node.IfTrue, emit: emitResult);
        Walk(node.IfFalse, emit: emitResult);
        return node;
    }

    protected override Expression VisitIndex(IndexExpression node)
    {
        if (_emit && node.Indexer is { } property && DependsOnLambdaParameter(node.Object)) Add(property.DeclaringType ?? node.Object!.Type, property);
        Walk(node.Object, emit: false);
        foreach (var argument in node.Arguments) Walk(argument, emit: true);
        return node;
    }

    private bool DependsOnLambdaParameter(Expression? expression)
    {
        if (expression is null) return false;
        var finder = new ParameterDependencyVisitor(_parameters);
        finder.Visit(expression);
        return finder.Found;
    }

    private sealed class ParameterDependencyVisitor(Dictionary<ParameterExpression, int> parameters) : ExpressionVisitor
    {
        public bool Found { get; private set; }

        public override Expression? Visit(Expression? node)
        {
            if (Found || node is null) return node;
            return base.Visit(node);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (parameters.ContainsKey(node)) Found = true;
            return node;
        }
    }
}