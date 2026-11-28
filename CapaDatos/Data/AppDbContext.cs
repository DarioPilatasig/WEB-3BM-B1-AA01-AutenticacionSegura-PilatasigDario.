using CapaDatos.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CapaDatos.Data;

public class AppDbContext : IdentityDbContext<UsuarioApp>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
}