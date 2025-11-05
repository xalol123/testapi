using System.Text;
using System.Collections.Immutable;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.EntityFrameworkCore;
using ExcelDataReader;
using Serilog.Core;
using ClosedXML.Excel;
using System.Data;
using Microsoft.AspNetCore.Authorization;

namespace TodoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class otSyncedIdentitiesController : ControllerBase
{
    private readonly Api _context;
    private readonly ILogger _logger;
    public otSyncedIdentitiesController(Api context, ILogger<otSyncedIdentities> logger)
    {
        _context = context;
        _logger = logger;
    }

    readonly Utils utils = new();

    [HttpGet("Get/{id}")]
    public async Task<ActionResult<otSyncedIdentities>> GetIdentity(int id)
    {
        var identity = await _context.otSyncedIdentities.FindAsync(id);

        if (identity == null)
            return NotFound($"[{DateTime.Now}] L'id {id} ne correspond à aucun élément de la table.");
        return Ok(identity);
    }

    [HttpGet("GetAll")]
    public async Task<ActionResult<IEnumerable<otSyncedIdentities>>> GetIdentities(
        [FromQuery] string? page,
        [FromQuery] string? sort,
        [FromQuery] string? filter)
    {
        var query = _context.otSyncedIdentities.AsQueryable();

        if (string.IsNullOrEmpty(page) && string.IsNullOrEmpty(sort) && string.IsNullOrEmpty(filter))
            return Ok(await query.ToListAsync());
        if (!string.IsNullOrEmpty(sort))
        {
            sort = sort.ToLower();
            var sortParams = sort.Split(':');
            var sortField = sortParams[0];
            string sortOrder = "asc";
            if (sortParams.Length > 1 && !string.IsNullOrEmpty(sortParams[1]))
                sortOrder = sortParams[1];
            switch (sortField)
            {
                case "lastname":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.lastName) : query.OrderByDescending(i => i.lastName);
                    break;
                case "firstname":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.firstName) : query.OrderByDescending(i => i.firstName);
                    break;
                case "nompatronymique":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.nomPatronymique) : query.OrderByDescending(i => i.nomPatronymique);
                    break;
                case "sexe":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.sexe) : query.OrderByDescending(i => i.sexe);
                    break;
                case "datanaissance":
                    query = sortOrder == "asc"
                        ? query.AsEnumerable()
                            .OrderBy(i => DateTime.TryParse(i.DateNaissance, out var d) ? d : DateTime.MinValue)
                            .AsQueryable()
                        : query.AsEnumerable()
                            .OrderByDescending(i => DateTime.TryParse(i.DateNaissance, out var d) ? d : DateTime.MinValue)
                            .AsQueryable();
                    break;
                case "name":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.Name) : query.OrderByDescending(i => i.Name);
                    break;
                case "codeetab":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.codeEtab) : query.OrderByDescending(i => i.codeEtab);
                    break;
                case "nometab":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.nomEtab) : query.OrderByDescending(i => i.nomEtab);
                    break;
                case "groupname":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.groupName) : query.OrderByDescending(i => i.groupName);
                    break;
                case "accountname":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.accountName) : query.OrderByDescending(i => i.accountName);
                    break;
                case "initialpassword":
                    query = sortOrder == "asc" ? query.OrderBy(i => i.initialPassword) : query.OrderByDescending(i => i.initialPassword);
                    break;
                default:
                    break;
            }
        }
        if (!string.IsNullOrEmpty(filter))
        {
            filter = filter.ToLower();
            query = query.Where(i => i.ObjectType.ToLower().Contains(filter)
            || i.lastName.ToLower().Contains(filter) || i.firstName.ToLower().Contains(filter)
            || i.nomPatronymique.ToLower().Contains(filter) || i.sexe.ToLower().Contains(filter)
            || i.DateNaissance.ToLower().Contains(filter) || i.Name.ToLower().Contains(filter)
            || i.codeEtab.ToLower().Contains(filter) || i.nomEtab.ToLower().Contains(filter)
            || i.groupName.ToLower().Contains(filter) || i.accountName.ToLower().Contains(filter)
            || i.initialPassword.ToLower().Contains(filter));
        }
        if (!string.IsNullOrEmpty(page))
        {
            page = page.ToLower();
            var pageParams = page.Split(':');
            var selectedPage = pageParams[0];
            if (!utils.IsStringInteger(selectedPage))
                return BadRequest($"[{DateTime.Now}] Le paramètre doit être un nombre entier.");
            int pageNb = Int32.Parse(selectedPage);
            int pageSize = 15; // nb d'elems par page par défaut
            if (pageParams.Length > 1 && utils.IsStringInteger(pageParams[1]))
            {
                pageSize = Int32.Parse(pageParams[1]);
            }
            query = query
                .Skip((pageNb - 1) * pageSize)
                .Take(pageSize);
        }
        if (query.ToList().Count == 0)
        {
            return NoContent();
        }
        return Ok(query.ToList());
    }

    [HttpPost("Create")]
    public async Task<ActionResult<otSyncedIdentities>> CreateIdentity(otSyncedIdentities identity)
    {
        var identities = _context.otSyncedIdentities.AsQueryable();

        foreach (var elem in identities)
        {
            if (elem.ObjectId == identity.ObjectId || (elem.firstName == identity.firstName
            && elem.lastName == identity.lastName && elem.sexe == identity.sexe && elem.DateNaissance == identity.DateNaissance))
            {
                return Conflict($"[{DateTime.Now}] Cette identité existe déjà dans la base.");
            }
        }
        identity.Name = null;
        identity.nomPatronymique = null;
        _context.otSyncedIdentities.Add(identity);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetIdentity), new { id = identity.ObjectId }, identity);
    }

    [HttpPut("Update/{id}")]
    public async Task<ActionResult> UpdateIdentity(int id, [FromBody] otSyncedIdentities updateIdentity)
    {
        var identity = await _context.otSyncedIdentities.FindAsync(id);
        var identities = _context.otSyncedIdentities.AsQueryable();

        if (identity == null)
            return NotFound($"[{DateTime.Now}] L'id {id} ne correspond à aucun élément de la table.");
        identity.ObjectType = updateIdentity.ObjectType;
        identity.lastName = updateIdentity.lastName;
        identity.firstName = updateIdentity.firstName;
        identity.nomPatronymique = updateIdentity.nomPatronymique;
        identity.sexe = updateIdentity.sexe;
        identity.DateNaissance = updateIdentity.DateNaissance;
        identity.Name = updateIdentity.Name;
        identity.codeEtab = updateIdentity.codeEtab;
        identity.nomEtab = updateIdentity.nomEtab;
        identity.groupName = updateIdentity.groupName;
        identity.accountName = updateIdentity.accountName;
        identity.initialPassword = updateIdentity.initialPassword;
        foreach (var elem in identities)
        {
            if (elem.ObjectId != identity.ObjectId && elem.firstName == identity.firstName
            && elem.lastName == identity.lastName && elem.sexe == identity.sexe && elem.DateNaissance == identity.DateNaissance)
            {
                return Conflict($"[{DateTime.Now}] Cette identité existe déjà dans la base.");
            }
        }
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("Delete/{id}")]
    public async Task<ActionResult> DeleteIdentity(int id)
    {
        var identity = await _context.otSyncedIdentities.FindAsync(id);

        if (identity == null)
            return NotFound($"[{DateTime.Now}] L'id {id} ne correspond à aucun élément de la table.");
        _context.otSyncedIdentities.Remove(identity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("Export")]
    public async Task<ActionResult> Export([FromQuery] List<int> ids)
    {
        List<otSyncedIdentities>? identities;
        if (ids == null || ids.Count == 0)
            identities = await _context.otSyncedIdentities.ToListAsync();
        else
        {
            identities = await _context.otSyncedIdentities
                .Where(i => ids.Contains(i.ObjectId))
                .ToListAsync();
        }
        if (identities.Count == 0)
        {
            return NoContent();
        }
        var dataTable = new DataTable("Identity");
        List<string> columns = new List<string> {"ObjectType", "lastName", "firstName", "nomPatronymique",
        "sexe", "DateNaissance", "Name", "codeEtab", "nomEtab", "groupName", "accountName",
            "initialPassword" };

        dataTable.Columns.Add("ObjectId", typeof(int));
        foreach (var column_name in columns)
        {
            dataTable.Columns.Add(column_name, typeof(string));
        }
        foreach (var item in identities)
        {
            dataTable.Rows.Add(
                item.ObjectId, item.ObjectType, item.lastName, item.firstName,
                item.nomPatronymique, item.sexe, item.DateNaissance, item.Name,
                item.codeEtab, item.nomEtab, item.groupName, item.accountName, item.initialPassword
            );
        }
        using (XLWorkbook wb = new XLWorkbook())
        {
            wb.Worksheets.Add(dataTable);
            using (MemoryStream stream = new MemoryStream())
            {
                wb.SaveAs(stream);
                return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "Data.xlsx");
            }
        }
    }

    [HttpPost("Import")]
    public async Task<IActionResult> Import(IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest($"[{DateTime.Now}] Fichier vide ou invalide.");
            int NbErrors = 0;
            string errors = $"[{DateTime.Now}]\n";
            int NbImports = 0; 
            var identities = _context.otSyncedIdentities.AsQueryable();
            var uploadsFolder = $"{Directory.GetCurrentDirectory()}";
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);
            var filePath = Path.Combine(uploadsFolder, file.FileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }
            using (var stream = System.IO.File.Open(filePath, FileMode.Open, FileAccess.Read))
            {
                using var reader = ExcelReaderFactory.CreateReader(stream);
                do
                {
                    reader.Read(); // pour sauter la ligne avec le nom des colonnes
                    int rowNumber = 1;
                    while (reader.Read())
                    {
                        rowNumber++;
                        bool hasError = false;
                        for (int i = 1; i < 12; i++)
                        {
                            if (reader.GetValue(i) == null){
                                errors += $"Cellule vide ou incorrecte à la ligne {rowNumber} colonne {i + 1}.\n";
                                hasError = true;
                                NbErrors++;
                                //return BadRequest($"[{DateTime.Now}] Cellule vide ou incorrecte à la ligne {rowNumber} colonne {i}.");
                            }
                        }
                        if (hasError)
                        {
                            continue;
                        }
                        otSyncedIdentities identity = new otSyncedIdentities
                        {
                            ObjectType = reader.GetValue(0)?.ToString() ?? string.Empty,
                            lastName = reader.GetValue(1)?.ToString() ?? string.Empty,
                            firstName = reader.GetValue(2)?.ToString() ?? string.Empty,
                            nomPatronymique = reader.GetValue(3)?.ToString() ?? string.Empty,
                            sexe = reader.GetValue(4)?.ToString() ?? string.Empty,
                            DateNaissance = reader.GetValue(5) is DateTime dt ? dt.ToString("dd/MM/yyyy") : reader.GetValue(6)?.ToString() ?? string.Empty,
                            Name = reader.GetValue(6)?.ToString() ?? string.Empty,
                            codeEtab = reader.GetValue(7)?.ToString() ?? string.Empty,
                            nomEtab = reader.GetValue(8)?.ToString() ?? string.Empty,
                            groupName = reader.GetValue(9)?.ToString() ?? string.Empty,
                            accountName = reader.GetValue(10)?.ToString() ?? string.Empty,
                            initialPassword = reader.GetValue(11)?.ToString() ?? string.Empty
                        };
                        foreach (var elem in identities)
                        {
                            if (elem.ObjectId == identity.ObjectId || (elem.firstName == identity.firstName
                            && elem.lastName == identity.lastName && elem.sexe == identity.sexe && elem.DateNaissance == identity.DateNaissance))
                            {
                                errors += $"Cette identité (login: {elem.accountName}) existe déjà dans la base.\n";
                                hasError = true;
                                NbErrors++;
                                //return Conflict($"[{DateTime.Now}] Cette identité existe déjà dans la base.");
                            }
                        }
                        if (hasError)
                        {
                            continue;
                        }
                        NbImports++;
                        await _context.AddAsync(identity);
                    }
                } while (reader.NextResult());
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    var inner = ex.InnerException?.Message ?? ex.Message;
                    return BadRequest($"[{DateTime.Now}] Erreur en sauvegardant les modifications: {inner}");
                }
            }
            if (NbErrors > 0)
            {
                if (NbImports == 1)
                {
                    errors+= $"{NbImports} élément importé.";
                } else if (NbImports > 1)
                {
                    errors+= $"{NbImports} éléments importés.";
                }
                return BadRequest(errors);
            }
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("Count")]
    public async Task<ActionResult> GetCount()
    {
        var count = await _context.otSyncedIdentities.CountAsync();

        return Ok(count);
    }

    [HttpDelete("DeleteMany")]
    public async Task<ActionResult> DeleteMany([FromQuery] List<int> ids)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => ids.Contains(i.ObjectId))
            .ToListAsync();
        var foundIds = identities.Select(i => i.ObjectId).ToList();
        var notFoundIds = new List<int>();
        string errors = $"[{DateTime.Now}]\n";

        foreach (var id in ids)
        {
            if (!foundIds.Remove(id))
            {
                notFoundIds.Add(id); 
            }
        }
        int nbDelete = identities.Count;
        int nbErrors = notFoundIds.Count;
    
        _context.otSyncedIdentities.RemoveRange(identities);
        await _context.SaveChangesAsync();
        if (nbErrors > 0)
        {
            errors += $"Ids introuvables: {string.Join(", ", notFoundIds)}\n";
            if (nbDelete == 1)
            {
                errors += $"{nbDelete} élément supprimé.";
            } else if (nbDelete > 1)
            {
                errors += $"{nbDelete} éléments supprimés.";
            }
            return BadRequest(errors);
        }
        return NoContent();
    }

    /*----------------------------------------------------------------------------------------------------------------------------------*/
    /*
        fix ?:
        import : ne pas s'arrêter à erreur cellule, ou à import identité déjà existante 
        DeleteMany: msg pour doublons

        erreurs:
        - peut pas add identité car recherche d'homonyme concluante
        - peut pas exporter car DB vide
        - erreur/s dans importation de xlsx
        - msg api reconnexion par qq chose de plus friendly

        interface + friendly ?
        theme selon theme par défaut du navigateur
        sauvegarder params dans navigateur (même après actualisation)
    */
    /*----------------------------------------------------------------------------------------------------------------------------------*/

    [HttpDelete]
    [Route("DeleteAll")]
    public async Task<ActionResult> DeleteIdentities()
    {
        var identity = await _context.otSyncedIdentities.ToListAsync();

        if (identity == null || identity.Count == 0)
            return NotFound();
        _context.otSyncedIdentities.RemoveRange(identity);
        await _context.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("Filter")]
    public async Task<ActionResult<IEnumerable<otSyncedIdentities>>> GetByFilter(
        [FromQuery] string? lastName,
        [FromQuery] string? firstName,
        [FromQuery] string? codeEtab)
    {
        var query = _context.otSyncedIdentities.AsQueryable();

        if (!string.IsNullOrEmpty(lastName))
            query = query.Where(i => i.lastName == lastName);
        if (!string.IsNullOrEmpty(firstName))
            query = query.Where(i => i.firstName == firstName);
        if (!string.IsNullOrEmpty(codeEtab))
            query = query.Where(i => i.codeEtab == codeEtab);
        var results = await query.ToListAsync();
        if (results.Count == 0)
            return NotFound();
        return Ok(results);
    }
    [HttpGet("get-etab")]
    public async Task<ActionResult<IEnumerable<otSyncedIdentities>>> GetByEtab([FromQuery] string etab)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => i.codeEtab == etab)
            .ToListAsync();

        if (identities == null || identities.Count == 0)
            return NotFound();
        return Ok(identities);
    }
    [HttpDelete("delete-etab")]
    public async Task<ActionResult> DeleteByEtab([FromQuery] string etab)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => i.codeEtab == etab)
            .ToListAsync();

        if (identities == null || identities.Count == 0)
            return NotFound();
        _context.otSyncedIdentities.RemoveRange(identities);
        await _context.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("get-lastName")]
    public async Task<ActionResult<IEnumerable<otSyncedIdentities>>> GetByLastName([FromQuery] string lastName)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => i.lastName == lastName)
            .ToListAsync();

        if (identities == null || identities.Count == 0)
            return NotFound();
        return identities;
    }
    [HttpDelete("delete-lastName")]
    public async Task<ActionResult> DeleteByLastName([FromQuery] string lastName)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => i.lastName == lastName)
            .ToListAsync();

        if (identities == null || identities.Count == 0)
            return NotFound();
        _context.otSyncedIdentities.RemoveRange(identities);
        await _context.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("get-group")]
    public async Task<ActionResult<IEnumerable<otSyncedIdentities>>> GetByGroup([FromQuery] string group)
    {
        var identities = await _context.otSyncedIdentities
            .Where(i => i.groupName == group)
            .ToListAsync();

        if (identities == null || identities.Count == 0)
            return NotFound();
        return Ok(identities);
    }
}
