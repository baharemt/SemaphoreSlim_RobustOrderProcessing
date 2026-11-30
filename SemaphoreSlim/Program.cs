using Microsoft.Extensions.Logging;
 
using var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddConsole());

var logger = loggerFactory.CreateLogger("OrderProcessor");

var orderIds = new[] { 101, 102, 103, 104, 105 };

var processor = new OrderProcessor(logger);

var results = await processor.ProcessOrdersAsync(orderIds);

Console.WriteLine($"Total: {results.Length}");

Console.WriteLine(
    $"Successful: {results.Count(x => x.Success)}");

Console.WriteLine(
    $"Failed: {results.Count(x => !x.Success)}");

public record OrderResult(int OrderId, bool Success);

public class OrderProcessor
{
    private readonly ILogger _logger;

    public OrderProcessor(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<OrderResult[]> ProcessOrdersAsync(
        IEnumerable<int> orderIds)
    {
        using var semaphore = new SemaphoreSlim(10, 10);

        var tasks = orderIds.Select(async orderId =>
        {
            await semaphore.WaitAsync();

            try
            {
                return await ProcessOrderAsync(orderId);
            }
            finally
            {
                semaphore.Release();
            }
        }).ToArray();

        return await Task.WhenAll(tasks);

        //for better scalability, you can use Parallel.ForEachAsync instead of SemaphoreSlim.
        await Parallel.ForEachAsync(
    orderIds,
    new ParallelOptions
    {
        MaxDegreeOfParallelism = 10
    },
    async (orderId, token) =>
    {
        await ProcessOrderAsync(orderId);
    });

    }

    private async Task<OrderResult> ProcessOrderAsync(
        int orderId)
    {
        try
        {
            await Task.Delay(300);

            if (orderId == 102 || orderId == 104)
            {
                throw new InvalidOperationException(
                    $"Order {orderId} failed.");
            }

            Console.WriteLine(
                $"Order {orderId} processed successfully.");

            return new OrderResult(orderId, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Order {OrderId} processing failed.",
                orderId);

            return new OrderResult(orderId, false);
        }
    }
}