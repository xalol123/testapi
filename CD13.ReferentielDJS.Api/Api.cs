using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer;

[Table("otSyncedIdentities")]
public class otSyncedIdentities
{
    [Key]
    public int ObjectId { get; set; }
    public required string ObjectType { get; set; }
    public required string lastName { get; set; }
    public required string firstName { get; set; }
    public string? nomPatronymique { get; set; }
    public required string sexe { get; set; }
    public required string DateNaissance { get; set; }
    public string? Name { get; set; }
    public required string codeEtab { get; set; }
    public required string nomEtab { get; set; }
    public required string groupName { get; set; }
    public required string accountName { get; set; }
    public required string initialPassword { get; set; }
}

/*public class otSyncedIdentitiesDTO
{

}*/

public class Api : DbContext
{
    public Api(DbContextOptions<Api> options) : base(options) { }

    public DbSet<otSyncedIdentities> otSyncedIdentities { get; set; }
}
