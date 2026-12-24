using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace LoggingAsync_NetCore
{
    static class Program
    {
        static async Task Main()
        {
            // disposing the factory writes the remaining messages to the console
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddSimpleConsole(options => options.SingleLine = true));
            LogAttribute.LoggerFactory = loggerFactory;

            var service = new OrderService();
            service.CalculatePrice(3, 5);
            await service.LoadAsync(1);

            try
            {
                await service.LoadAsync(-1);
            }
            catch (ArgumentException)
            {
                // logged by the aspect
            }
        }
    }

    [Log] // all methods of the class
    public class OrderService
    {
        public int CalculatePrice(int count, int price) => count * price;

        public async Task<string> LoadAsync(int id)
        {
            await Task.Delay(100);
            if (id < 0)
                throw new ArgumentException("There is no order " + id);

            return "Order " + id;
        }
    }
}
