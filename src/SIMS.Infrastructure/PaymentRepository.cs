using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class PaymentRepository(SimsDbContext db) : IPaymentRepository
{
    public async Task<decimal> GetBalanceAsync(
        int studentId,
        CancellationToken ct) => await db.Students
        .Where(s => s.StudentId == studentId)
        .Select(
            s => s.Enrollments.Sum(
                e => (decimal)e.Course.Credits * e.Course.Program.TuitionFeePerCredit)
                - s.Payments
                    .Where(p => p.Status == PaymentStatus.Succeeded)
                    .Sum(p => (decimal?)p.Amount) ?? 0m)
        .SingleOrDefaultAsync(ct);

    public Task AddAsync(Payment p, CancellationToken ct) =>
        db.Payments.AddAsync(p, ct).AsTask();

    public Task SaveAsync(CancellationToken ct) =>
        db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<PaymentDto>> ListAsync(
        int? studentId,
        int page,
        int pageSize,
        CancellationToken ct) => await db.Payments
        .AsNoTracking()
        .Where(x => studentId == null || x.StudentId == studentId)
        .OrderByDescending(x => x.PaidAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(
            x => new PaymentDto(
                x.PaymentId,
                x.StudentId,
                x.Amount,
                x.Method,
                x.Status,
                x.PaidAt,
                x.Message))
        .ToListAsync(ct);
}
