using RequestProcessor.Interfaces;

namespace RequestProcessor
{
    public record Order(Guid Id, int CurrentStatusId, Guid? ProcessId);
    public record OrderStatusChangeRequest(Guid OrderId, int TargetStatusId);

    public class TestStorage : IOrderStorage
    {
        public async Task<Order[]> Get(IEnumerable<Guid> orderIds)
        {
            var orderArray = new Order[2] {
                new Order(new Guid("3ad496a8-9fb0-470c-bd98-432a27e087d9"), 1, null),
                new Order(new Guid("14905df9-67d3-4c60-9d12-03be2cc51cc5"), 2, new Guid("14905df9-67d3-4c60-9d12-03be2cc51cc5"))};

            return orderArray.Where(o => orderIds.Contains(o.Id)).ToArray();
        }
    }

    public class TestStatusChanger : IOrderStatusChanger
    {
        public async void SetStatus(IEnumerable<OrderStatusChangeRequest> orderStatusChangeRequests) { }
    }

    internal static class Program
    {
        static async Task Main(string[] args)
        {
            var requestProcessor = new RequestProcessor(
                new TestStorage(),
                new TestStatusChanger());

            //await requestProcessor.ChangeStatus(
            //    new List<OrderStatusChangeRequest>()
            //    {
            //        new(new Guid("14905df9-67d3-4c60-9d12-03be2cc51cc5"), 1),
            //        new(new Guid("3ad496a8-9fb0-470c-bd98-432a27e087d9"), 1),
            //        new(new Guid("288ffd07-2ff7-49fe-a24b-887fa4fa2d23"), 3)
            //    });

            await requestProcessor.ChangeStatus(
                new List<OrderStatusChangeRequest>()
                {
                    new(new Guid("3ad496a8-9fb0-470c-bd98-432a27e087d9"), 4)
                });
        }
    }

    internal class RequestProcessor
    {
        private readonly IOrderStorage _orderStorage;
        private readonly IOrderStatusChanger _orderStatusChanger;

        internal RequestProcessor(IOrderStorage orderStorage, IOrderStatusChanger orderStatusChanger)
        {
            _orderStorage = orderStorage;
            _orderStatusChanger = orderStatusChanger;
        }

        internal async Task<OperationResult> ChangeStatus(IEnumerable<OrderStatusChangeRequest> orderStatusChangeRequests)
        {
            OperationResult operationResult = new();

            var orders = await _orderStorage.Get(orderStatusChangeRequests.Select(r => r.OrderId));

            List<Guid> missingOrderIdList = new();
            List<Guid> sameTargetStatusOrderIdList = new();
            List<Guid> inProcessOrderIdList = new();

            // Получение id заказов, отсутствующих в хранилище.
            if (orders.Length != orderStatusChangeRequests.Count())
            {
                foreach (var orderStatusChangeRequest in orderStatusChangeRequests)
                {
                    var isOrderExists = orders.Any(o => o.Id.Equals(orderStatusChangeRequest.OrderId));
                    if (!isOrderExists) missingOrderIdList.Add(orderStatusChangeRequest.OrderId);
                }
            }

            // Получение id заказов с текущим статусом, соответствующим целевому.
            foreach (var orderStatusChangeRequest in orderStatusChangeRequests)
            {
                bool isSameTargetStatus = false;

                var matchingOrder = orders.FirstOrDefault(o => o.Id.Equals(orderStatusChangeRequest.OrderId));

                if (matchingOrder != null) isSameTargetStatus = matchingOrder.CurrentStatusId.Equals(orderStatusChangeRequest.TargetStatusId);
                if (isSameTargetStatus) sameTargetStatusOrderIdList.Add(orderStatusChangeRequest.OrderId);
            }

            // Получение id заказов, находящихся в работе.
            foreach (var order in orders)
            {
                if (order.ProcessId != null) inProcessOrderIdList.Add(order.Id);
            }

            if (missingOrderIdList.Count > 0) operationResult.Message +=
                $"Заказы с id {string.Join(", ", missingOrderIdList)} не найдены!\n";

            if (sameTargetStatusOrderIdList.Count > 0) operationResult.Message +=
                $"Заказы с id {string.Join(", ", sameTargetStatusOrderIdList)} имеют целевой статус, соответствующий текущему!\n";

            if (inProcessOrderIdList.Count > 0) operationResult.Message +=
                $"Заказы с id {string.Join(", ", inProcessOrderIdList)} находятся в работе!\n";

            if (operationResult.Message is null)
            {
                operationResult.Success = true;
                _orderStatusChanger.SetStatus(orderStatusChangeRequests);
                return operationResult;
            }

            return operationResult;
        }
    }
}
