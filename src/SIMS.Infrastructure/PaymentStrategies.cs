using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class CashPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.Cash;

    public Task<PaymentResult> PayAsync(PaymentRequest r, CancellationToken ct) =>
        Task.FromResult(
            new PaymentResult(
                PaymentStatus.Succeeded,
                "CASH-" + Guid.NewGuid().ToString("N")[..8],
                "Cash"));
}

public sealed class BankTransferPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.BankTransfer;

    public Task<PaymentResult> PayAsync(PaymentRequest r, CancellationToken ct) =>
        Task.FromResult(
            new PaymentResult(
                PaymentStatus.Succeeded,
                "BANK-" + Guid.NewGuid().ToString("N")[..8],
                "Bank transfer"));
}

public sealed class MomoPaymentStrategy : IPaymentStrategy
{
    public PaymentMethod Method => PaymentMethod.Momo;

    public Task<PaymentResult> PayAsync(PaymentRequest r, CancellationToken ct) =>
        Task.FromResult(
            new PaymentResult(
                PaymentStatus.Succeeded,
                "MOMO-" + Guid.NewGuid().ToString("N")[..8],
                "MoMo"));
}

public sealed class PaymentService(IPaymentRepository payments, IEnumerable<IPaymentStrategy> strategies) : IPaymentService
{
    public async Task<Result<PaymentDto>> PayAsync(PaymentRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
        {
            return Result<PaymentDto>.Failure("INVALID_AMOUNT", "Amount must be greater than zero.");
        }

        var balance = await payments.GetBalanceAsync(request.StudentId, ct);

        if (request.Amount > balance)
        {
            return Result<PaymentDto>.Failure("PAYMENT_EXCEEDS_BALANCE", "Payment cannot exceed the outstanding balance.");
        }

        var strategy = strategies.SingleOrDefault(x => x.Method == request.Method);

        if (strategy is null)
        {
            return Result<PaymentDto>.Failure("PAYMENT_METHOD_NOT_SUPPORTED", "The payment method is not supported.");
        }

        var result = await strategy.PayAsync(request, ct);
        var payment = new Payment
        {
            StudentId = request.StudentId,
            Amount = request.Amount,
            Method = request.Method,
            Status = result.Status,
            PaidAt = DateTime.UtcNow,
            ProviderReference = result.ProviderReference,
            Message = $"Tuition paid successfully via {result.ServiceName}.",
            RecordedByUserId = request.RecordedByUserId
        };

        await payments.AddAsync(payment, ct);
        await payments.SaveAsync(ct);

        return Result<PaymentDto>.Success(
            new PaymentDto(
                payment.PaymentId,
                payment.StudentId,
                payment.Amount,
                payment.Method,
                payment.Status,
                payment.PaidAt,
                payment.Message));
    }
}
