using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Domain.Entities;

public class StudentConfig: IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.RegistrationNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(s => s.GPA)
            .IsRequired();

        builder.Property(s => s.IsActive)
            .IsRequired();
        //for DTO behind sence in EF
         builder.Property<DateTime>("LastUpdated");
         //for Concurrency
         builder.Property(s => s.Version)
         .IsRowVersion();

         builder.HasQueryFilter(s => !s.IsDeleted);
    }
}