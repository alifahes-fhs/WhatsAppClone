using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly IConfiguration _config;

    public AuthController(UserManager<User> userManager, IConfiguration config)
    {
        _userManager = userManager;
        _config = config;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        // لما اليوزر يعمل register بننشئ حساب جديد ليه في قاعدة البيانات
        var user = new User {
            UserName = dto.Email,
            Email = dto.Email,
            DisplayName = dto.DisplayName
        };
        // بنستخدم UserManager اللي جاي من Identity عشان ننشئ اليوزر الجديد في قاعدة البيانات

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded) return BadRequest(result.Errors);

        return Ok("User created successfully");
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        // 1. دور على اليوزر بالـ email
        var user = await _userManager.FindByEmailAsync(dto.Email);
        // 2. لو لقيتهش رجع Unauthorized
        if (user == null) return Unauthorized("Invalid credentials");
        // 3. لو لقيته, اتأكد إن الباسورد صح

        var validPassword = await _userManager.CheckPasswordAsync(user, dto.Password);
        if (!validPassword) return Unauthorized("Invalid credentials");

        var token = GenerateJwt(user);
        return Ok(new { token });
    }

    private string GenerateJwt(User user)
    {
        // لما اليوزر يعمل login بنعمل JWT Token عشان يستخدمه في كل request بعد كده عشان يثبت هويته
        var claims = new[] {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim(ClaimTypes.Name, user.DisplayName)
        };
        // بنستخدم secret key اللي في appsettings.json عشان نوقع بيه ال token

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }


    [HttpPost("upload-avatar")]
[Authorize]
public async Task<IActionResult> UploadAvatar(IFormFile file)
{
    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    if (file == null || file.Length == 0)
        return BadRequest("No file uploaded");

    var ext = Path.GetExtension(file.FileName).ToLower();
    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
        return BadRequest("Only jpg and png allowed");

    var fileName = $"{userId}{ext}";
    var path = Path.Combine("wwwroot", "images", fileName);

    using (var stream = new FileStream(path, FileMode.Create))
    {
        await file.CopyToAsync(stream);
    }

    var user = await _userManager.FindByIdAsync(userId);
    user!.AvatarUrl = $"/images/{fileName}";
    await _userManager.UpdateAsync(user);

    return Ok(new { avatarUrl = user.AvatarUrl });
}

[HttpGet("me")]
[Authorize]
public async Task<IActionResult> GetMe()
{
    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    var user = await _userManager.FindByIdAsync(userId);

    return Ok(new {
        displayName = user!.DisplayName,
        email = user.Email,
        avatarUrl = user.AvatarUrl
    });
}


[HttpGet("status/{userId}")]
[Authorize]
public async Task<IActionResult> GetStatus(string userId)
{
    var user = await _userManager.FindByIdAsync(userId);
    if (user == null) return NotFound();

    return Ok(new {
        isOnline = user.IsOnline,
        lastSeen = user.LastSeen
    });
}


    
}