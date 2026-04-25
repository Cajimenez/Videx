namespace Videx.Application.Interfaces.Services;

public interface IPaymentServiceFactory
{
    IPaymentService GetPaymentService(string provider);
    IPaymentService GetService(string provider);
}
