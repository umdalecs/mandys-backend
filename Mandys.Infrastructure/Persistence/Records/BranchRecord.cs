using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Mandys.Domain;

namespace Mandys.Infrastructure.Persistence.Records;

public class BranchRecord : Record
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;
    [Required]
    [MaxLength(50)]
    public string Address { get; set; } = string.Empty;
    [Required]
    public bool WarehouseOnly { get; set; } = false;
    public ICollection<UserRecord> Users { get; set; } = [];
    public ICollection<BranchStorageRecord> BranchStorages { get; set; } = [];
    public ICollection<BranchStorageHistoryRecord> BranchStorageHistories { get; set; } = [];
    public ICollection<OrderRecord> Orders { get; set; } = [];
    public ICollection<CashRegisterTransactionRecord> CashRegisterTransactions { get; set; } = [];
}
