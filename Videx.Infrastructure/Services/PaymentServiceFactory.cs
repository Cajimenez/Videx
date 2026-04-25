using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

public class PaymentServiceFactory : IPaymentServiceFactory
{
    private readonly IEnumerable<IPaymentService> _services;

    public PaymentServiceFactory(IEnumerable<IPaymentService> services)
        => _services = services;

    public IPaymentService GetPaymentService(string provider)
        => _services.FirstOrDefault(s => s.PaymentProvider.Equals(provider, StringComparison.OrdinalIgnoreCase))
           ?? throw new InvalidOperationException($"Payment provider '{provider}' not supported.");

    public IPaymentService GetService(string provider)
        => GetPaymentService(provider);
}
