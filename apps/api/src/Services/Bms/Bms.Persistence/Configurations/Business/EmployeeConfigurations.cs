using Bms.Domain.Common.Attachments;
using Bms.Domain.Hrm.Employees;
using Bms.Domain.Hrm.Positions;
using Bms.Persistence.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bms.Persistence.Configurations.Business;

internal sealed class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable(TableNames.Positions, TableNames.HrmSchema);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(255).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
    }
}

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable(TableNames.Employees, TableNames.HrmSchema);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Gender).HasMaxLength(20);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.EmploymentType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.IdentityNumber).HasMaxLength(20);
        builder.Property(x => x.PersonalTaxCode).HasMaxLength(20);
        builder.Property(x => x.InsuranceNumber).HasMaxLength(20);
        builder.Property(x => x.BankCode).HasMaxLength(50);
        builder.Property(x => x.BankAccountNumber).HasMaxLength(50);

        // Mã nhân viên không trùng trong khách hàng (BR-HRM-04), không chỉ trong công ty
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");

        builder.HasMany(x => x.Assignments).WithOne().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmployeeAssignmentConfiguration : IEntityTypeConfiguration<EmployeeAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeAssignment> builder)
    {
        builder.ToTable(TableNames.EmployeeAssignments, TableNames.HrmSchema);
        builder.HasIndex(x => x.EmployeeId);
        builder.HasIndex(x => x.DepartmentId);
        builder.HasIndex(x => x.ProjectId);
    }
}

internal sealed class EmployeeStatusEntryConfiguration : IEntityTypeConfiguration<EmployeeStatusEntry>
{
    public void Configure(EntityTypeBuilder<EmployeeStatusEntry> builder)
    {
        builder.ToTable(TableNames.EmployeeStatusEntries, TableNames.HrmSchema);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.HasIndex(x => x.EmployeeId);
    }
}

internal sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable(TableNames.Attachments, TableNames.SystemSchema);
        builder.Property(x => x.OwnerType).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.CompanyId, x.OwnerType, x.OwnerId });
    }
}
