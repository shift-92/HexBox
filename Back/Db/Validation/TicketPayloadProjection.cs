using System.Linq.Expressions;

namespace Back.Db.Validation;

internal sealed class TicketPayloadProjection : ExpressionVisitor
{
    private bool _readsPayload;

    public static bool ReadsPayload(Expression expression)
    {
        var visitor = new TicketPayloadProjection();
        visitor.Visit(expression);
        return visitor._readsPayload || TerminalMemberVisitor.Collect(expression)
            .Any(m => ContainsTicket(m.Property?.PropertyType ?? m.ClassType));
    }

    private static bool ContainsTicket(Type type) =>
        type == typeof(Ticket) || type == typeof(TicketAction) ||
        (type.IsGenericType && type.GetGenericArguments().Any(ContainsTicket));

    protected override Expression VisitMember(MemberExpression node)
    {
        if ((node.Member.DeclaringType == typeof(Ticket) && node.Member.Name is nameof(Ticket.OriginalJson) or nameof(Ticket.CurrentJson))
            || (node.Member.DeclaringType == typeof(TicketAction) && node.Member.Name is nameof(TicketAction.ActionJson) or nameof(TicketAction.RequestJson)))
            _readsPayload = true;
        return base.VisitMember(node);
    }
}
