using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ContactController : ControllerBase
{
    private readonly AppDbContext _db;

    public ContactController(AppDbContext db)
    {
        _db = db;
    }

    // اضف contact جديد
    [HttpPost]
    public async Task<IActionResult> AddContact(AddContactDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var contactUser = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (contactUser == null) return NotFound("User not found");

        if (contactUser.Id == userId) return BadRequest("Cannot add yourself");

        var exists = await _db.Contacts.AnyAsync(c => c.OwnerId == userId && c.ContactUserId == contactUser.Id);
        if (exists) return BadRequest("Contact already added");

        var contact = new Contact
        {
            OwnerId = userId,
            ContactUserId = contactUser.Id
        };

        _db.Contacts.Add(contact);
        await _db.SaveChangesAsync();

        return Ok(new ContactDto(contactUser.Id, contactUser.DisplayName, contactUser.Email!));
    }

    // جيب كل الـ contacts
    [HttpGet]
    public async Task<IActionResult> GetContacts()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var contacts = await _db.Contacts
            .Where(c => c.OwnerId == userId)
            .Include(c => c.ContactUser)
            .Select(c => new ContactDto(
                c.ContactUser.Id,
                c.ContactUser.DisplayName,
                c.ContactUser.Email!
            ))
            .ToListAsync();

        return Ok(contacts);
    }



    // مسح contact
[HttpDelete("{userId}")]
public async Task<IActionResult> DeleteContact(string userId)
{
    var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    var contact = await _db.Contacts
        .FirstOrDefaultAsync(c => c.OwnerId == ownerId && c.ContactUserId == userId);

    if (contact == null) return NotFound();

    _db.Contacts.Remove(contact);
    await _db.SaveChangesAsync();

    return Ok("Contact deleted");
}

// بلوك contact
[HttpPost("{userId}/block")]
public async Task<IActionResult> BlockContact(string userId)
{
    var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    var contact = await _db.Contacts
        .FirstOrDefaultAsync(c => c.OwnerId == ownerId && c.ContactUserId == userId);

    if (contact == null) return NotFound();

    contact.IsBlocked = true;
    await _db.SaveChangesAsync();

    return Ok("Contact blocked");
}
}