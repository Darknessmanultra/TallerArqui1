using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taller1.src.data;
using Taller1.src.dtos;
using Taller1.src.models;

namespace Taller1.src.controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly ApiDbContext _context;

        public UserController(ApiDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            return await _context.Users.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(Guid id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            return user;
        }

        [HttpPost]
        public async Task<ActionResult<User>> CreateUser(CreateUserDto dto)
        {
            if (!PasswordValidator.IsValid(dto.Password))
                return BadRequest("Password must be at least 8 characters long and contain uppercase, lowercase, number, and special character.");
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> PatchUser(Guid id, UpdateUserDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (!string.IsNullOrEmpty(dto.Email))
                user.Email = dto.Email;

            if (!string.IsNullOrEmpty(dto.Password))
                if (!PasswordValidator.IsValid(dto.Password))
                    return BadRequest("Password must be at least 8 characters long and contain uppercase, lowercase, number, and special character.");
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return NotFound();

            if (user.IsDeleted) return BadRequest("User already deleted.");

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;

            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("filter")]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers(
            [FromQuery] string? name,
            [FromQuery] string? email,
            [FromQuery] bool? isDeleted)
        {
            IQueryable<User> query = _context.Users.AsQueryable();

            if (isDeleted != null)
            {
                query = _context.Users.IgnoreQueryFilters();

                if (isDeleted == true)
                    query = query.Where(u => u.IsDeleted);
                else
                    query = query.Where(u => !u.IsDeleted);
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                query = query.Where(u => EF.Functions.ILike(u.Name, $"%{name}%"));
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                query = query.Where(u => EF.Functions.ILike(u.Email, $"%{email}%"));
            }

            var users = await query.ToListAsync();

            return Ok(users);
        }
    }

    public static class PasswordValidator
    {
        private static readonly Regex PasswordRegex =
            new Regex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$",
                    RegexOptions.Compiled);

        public static bool IsValid(string password)
        {
            return PasswordRegex.IsMatch(password);
        }
    }
}