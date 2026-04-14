namespace RequestProcessor.Interfaces
{
    internal interface IOrderStorage
    {
        public Task<Order[]> Get(IEnumerable<Guid> orderIds);
    }
}
