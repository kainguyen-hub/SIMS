namespace SIMS.Domain;

public enum PaymentMethod { Cash, BankTransfer, Momo }
public enum PaymentStatus { Pending, Succeeded, Failed }
public enum ImportJobStatus { Pending, Processing, Completed, CompletedWithErrors, Failed, Cancelled }
public enum UserRole { Admin, Lecturer, Student }
