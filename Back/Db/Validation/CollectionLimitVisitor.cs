using System.Linq.Expressions;
using System.Reflection;

namespace Back.Db.Validation;

/// <summary>
/// Обходит выражение и добавляет лимит на вложенные коллекции.
/// </summary>
public sealed class CollectionLimitVisitor : ExpressionVisitor
{
    private readonly int _limit;

    private static readonly MethodInfo EnumerableTake = FindMethod(typeof(Enumerable), nameof(Enumerable.Take), parameterCount: 2, predicate: m => m.GetParameters()[1].ParameterType == typeof(int));

    private static readonly MethodInfo QueryableTake = FindMethod(typeof(Queryable), nameof(Queryable.Take), parameterCount: 2, predicate: m => m.GetParameters()[1].ParameterType == typeof(int));

    private static readonly MethodInfo EnumerableToList = FindMethod(typeof(Enumerable), nameof(Enumerable.ToList), parameterCount: 1);

    private static readonly MethodInfo EnumerableToArray = FindMethod(typeof(Enumerable), nameof(Enumerable.ToArray), parameterCount: 1);

    public CollectionLimitVisitor(int limit = 10)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        _limit = limit;
    }

    public Expression<TDelegate> Rewrite<TDelegate>(Expression<TDelegate> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        new GroupingGuard().Visit(expression);
        var body = Visit(expression.Body)!;
        return expression.Update(body, expression.Parameters);
    }

    public IQueryable RewriteQuery(IQueryable query, bool limitRootCollection = false)
    {
        ArgumentNullException.ThrowIfNull(query);
        new GroupingGuard().Visit(query.Expression);
        if (!TryGetElementType(query.Expression.Type, out var elementType)) throw new NotSupportedException($"Выражение запроса '{query.Expression.Type}' не является последовательностью.");
        var expression = RewriteOutputSequence(query.Expression, elementType, limitRootCollection);
        return query.Provider.CreateQuery(expression);
    }

    /// <summary>
    /// Посещает только позиции, представляющие данные выдачи.
    /// Это намеренно НЕ обычный рекурсивный обход всех дочерних узлов.
    /// </summary>
    public override Expression? Visit(Expression? node)
    {
        if (node is null) return null;
        if (node is ConditionalExpression conditional) return conditional.Update(conditional.Test, Visit(conditional.IfTrue)!, Visit(conditional.IfFalse)!);
        if (node is UnaryExpression conversion && conversion.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked && conversion.Method is null && !conversion.Type.IsValueType && !conversion.Operand.Type.IsValueType) return conversion.Update(Visit(conversion.Operand)!);
        if (TryGetElementType(node.Type, out var elementType)) return RewriteOutputSequence(node, elementType);
        return node switch
        {
            NewExpression created => RewriteNew(created),
            MemberInitExpression initialized => RewriteMemberInit(initialized),
            _ => node
        };
    }

    private Expression RewriteOutputSequence(Expression node, Type elementType, bool limitResult = true)
    {
        if (node is MethodCallExpression call)
        {
            if (IsMaterialization(call))
            {
                var source = Visit(call.Arguments[0])!;
                return call.Update(call.Object, [source]);
            }
            if (IsSelect(call))
            {
                var selector = GetLambda(call.Arguments[1]);
                var newBody = Visit(selector.Body)!;
                var newSelector = Expression.Lambda(selector.Type, newBody, selector.Name, selector.TailCall, selector.Parameters);
                Expression selectorArgument = call.Method.DeclaringType == typeof(Queryable) ? Expression.Quote(newSelector) : newSelector;
                var projected = call.Update(call.Object, [call.Arguments[0], selectorArgument]);
                return limitResult ? LimitPreservingType(projected, elementType) : projected;
            }
            if (IsSelectManyWithResultSelector(call))
            {
                var selector = GetLambda(call.Arguments[2]);
                var newBody = Visit(selector.Body)!;
                var newSelector = Expression.Lambda(selector.Type, newBody, selector.Name, selector.TailCall, selector.Parameters);
                Expression selectorArgument = call.Method.DeclaringType == typeof(Queryable) ? Expression.Quote(newSelector) : newSelector;
                var projected = call.Update(call.Object, [call.Arguments[0], call.Arguments[1], selectorArgument]);
                return limitResult ? LimitPreservingType(projected, elementType) : projected;
            }
        }
        return limitResult ? LimitPreservingType(node, elementType) : node;
    }

    private NewExpression RewriteNew(NewExpression node)
    {
        var arguments = new Expression[node.Arguments.Count];
        for (int i = 0; i < arguments.Length; i++) arguments[i] = Visit(node.Arguments[i])!;
        return node.Update(arguments);
    }

    private MemberInitExpression RewriteMemberInit(MemberInitExpression node)
    {
        var created = RewriteNew(node.NewExpression);
        var bindings = node.Bindings.Select(RewriteBinding).ToArray();
        return node.Update(created, bindings);
    }

    private MemberBinding RewriteBinding(MemberBinding binding)
    {
        return binding switch
        {
            MemberAssignment assignment => assignment.Update(Visit(assignment.Expression)!),
            MemberMemberBinding nested => nested.Update(nested.Bindings.Select(RewriteBinding)),
            MemberListBinding => throw new NotSupportedException("Инициализаторы коллекций вида 'Items = { ... }' не поддерживаются. Используйте присваивание коллекции."),
            _ => throw new NotSupportedException($"Не поддерживается привязка '{binding.BindingType}'.")
        };
    }

    private Expression LimitPreservingType(Expression source, Type elementType)
    {
        Type originalType = source.Type;
        var limited = MakeTake(source, elementType);
        if (originalType.IsAssignableFrom(limited.Type)) return RestoreType(limited, originalType);
        if (originalType == elementType.MakeArrayType()) return Expression.Call(EnumerableToArray.MakeGenericMethod(elementType), limited);
        var listType = typeof(List<>).MakeGenericType(elementType);
        if (originalType.IsAssignableFrom(listType))
        {
            var materialized = Expression.Call(EnumerableToList.MakeGenericMethod(elementType), limited);
            return RestoreType(materialized, originalType);
        }
        throw new NotSupportedException($"Невозможно ограничить коллекцию типа '{originalType}' с сохранением статического типа. Используйте IEnumerable<T>, IQueryable<T>, List<T>, T[] или добавьте правило материализации.");
    }

    private Expression MakeTake(Expression source, Type elementType)
    {
        var queryableType = typeof(IQueryable<>).MakeGenericType(elementType);
        var definition = queryableType.IsAssignableFrom(source.Type) ? QueryableTake : EnumerableTake;
        return Expression.Call(definition.MakeGenericMethod(elementType), source, Expression.Constant(_limit));
    }

    private static Expression RestoreType(Expression expression, Type targetType) => expression.Type == targetType ? expression : Expression.Convert(expression, targetType);

    private static bool IsLinqMethod(MethodInfo method) => method.DeclaringType == typeof(Enumerable) || method.DeclaringType == typeof(Queryable);

    private static bool IsSelect(MethodCallExpression call) => IsLinqMethod(call.Method) && call.Method.Name == nameof(Enumerable.Select) && call.Arguments.Count == 2;

    private static bool IsSelectManyWithResultSelector(MethodCallExpression call) => IsLinqMethod(call.Method) && call.Method.Name == nameof(Enumerable.SelectMany) && call.Arguments.Count == 3;

    private static bool IsMaterialization(MethodCallExpression call) => call.Method.DeclaringType == typeof(Enumerable) && call.Arguments.Count == 1 && call.Method.Name is nameof(Enumerable.ToList) or nameof(Enumerable.ToArray);

    private static LambdaExpression GetLambda(Expression expression)
    {
        while (expression is UnaryExpression { NodeType: ExpressionType.Quote } quote) expression = quote.Operand;
        return expression as LambdaExpression ?? throw new NotSupportedException("Финальный селектор должен быть явно заданной лямбдой. Селекторы из переменных-делегатов не поддерживаются.");
    }

    private static bool TryGetElementType(Type type, out Type elementType)
    {
        if (type == typeof(string))
        {
            elementType = null!;
            return false;
        }
        var candidates = type.GetInterfaces().Prepend(type).Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>)).Select(t => t.GetGenericArguments()[0]).Distinct().ToArray();
        if (candidates.Length > 1) throw new NotSupportedException($"Тип '{type}' реализует несколько разных IEnumerable<T>.");
        if (candidates.Length == 1)
        {
            elementType = candidates[0];
            return true;
        }
        elementType = null!;
        return false;
    }

    private static MethodInfo FindMethod(Type declaringType, string name, int parameterCount, Func<MethodInfo, bool>? predicate = null)
    => declaringType.GetMethods(BindingFlags.Public | BindingFlags.Static).Single(m => m.Name == name && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == parameterCount && (predicate is null || predicate(m)));

    private sealed class GroupingGuard : ExpressionVisitor
    {
        public override Expression? Visit(Expression? node)
        {
            if (node is not null && IsGroupingType(node.Type)) throw new NotSupportedException("IGrouping<TKey,TElement> и ILookup<TKey,TElement> запрещены.");
            return base.Visit(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (IsLinqMethod(node.Method) && node.Method.Name is nameof(Enumerable.GroupBy) or nameof(Enumerable.GroupJoin) or nameof(Enumerable.ToLookup)) throw new NotSupportedException($"Оператор '{node.Method.Name}' запрещён.");
            return base.VisitMethodCall(node);
        }

        private static bool IsGroupingType(Type type) => type.GetInterfaces().Prepend(type).Any(t => t.IsGenericType && (t.GetGenericTypeDefinition() == typeof(IGrouping<,>) || t.GetGenericTypeDefinition() == typeof(ILookup<,>)));
    }
}