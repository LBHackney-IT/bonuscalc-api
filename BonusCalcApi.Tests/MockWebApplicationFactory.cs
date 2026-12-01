using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.Gateways.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace BonusCalcApi.Tests
{
    public class MockWebApplicationFactory<TStartup>
        : WebApplicationFactory<TStartup> where TStartup : class
    {
        private readonly DbContextOptionsBuilder<BonusCalcContext> _builder;

        public MockWebApplicationFactory(DbContextOptionsBuilder<BonusCalcContext> builder)
        {
            _builder = builder;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                Context = new BonusCalcContext(_builder.Options);
                services.AddSingleton(Context);

                var serviceProvider = services.BuildServiceProvider();
                var dbContext = serviceProvider.GetRequiredService<BonusCalcContext>();

                dbContext.Database.Migrate();
            });

            // Don't send to a real queue when retrying failed work order events
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(RepairsQueueGatewayMock.Object);
            });
        }
        public BonusCalcContext Context { get; set; }

        public Mock<IRepairsQueueGateway> RepairsQueueGatewayMock { get; } = new Mock<IRepairsQueueGateway>();
    }
}
