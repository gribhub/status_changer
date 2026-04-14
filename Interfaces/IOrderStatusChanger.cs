namespace RequestProcessor.Interfaces
{
    internal interface IOrderStatusChanger
    {
        void SetStatus(IEnumerable<OrderStatusChangeRequest> orderStatusChangeRequests);
    }
}
