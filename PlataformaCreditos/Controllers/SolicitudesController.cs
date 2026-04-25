using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlataformaCreditos.Data;
using PlataformaCreditos.Models;
using System.Security.Claims;

namespace PlataformaCreditos.Controllers
{
    [Authorize]
    public class SolicitudesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SolicitudesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 🔹 LISTADO
        public async Task<IActionResult> MisSolicitudes(
            EstadoSolicitud? estado,
            decimal? montoMin,
            decimal? montoMax,
            DateTime? fechaInicio,
            DateTime? fechaFin)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var query = _context.Solicitudes
                .Include(s => s.Cliente)
                .Where(s => s.Cliente.UsuarioId == userId)
                .AsQueryable();

            if (estado.HasValue)
                query = query.Where(s => s.Estado == estado);

            if (montoMin.HasValue)
                query = query.Where(s => s.MontoSolicitado >= montoMin);

            if (montoMax.HasValue)
                query = query.Where(s => s.MontoSolicitado <= montoMax);

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                if (fechaInicio > fechaFin)
                {
                    ModelState.AddModelError("", "Rango de fechas inválido");
                }
                else
                {
                    query = query.Where(s => s.FechaSolicitud >= fechaInicio && s.FechaSolicitud <= fechaFin);
                }
            }

            var lista = await query.ToListAsync();
            return View(lista);
        }

        // 🔹 DETALLE
        public async Task<IActionResult> Detalle(int id)
        {
            var solicitud = await _context.Solicitudes
                .Include(s => s.Cliente)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (solicitud == null)
                return NotFound();

            return View(solicitud);
        }

        // 🔹 GET CREAR
        public IActionResult Crear()
        {
            return View();
        }

        // 🔹 POST CREAR (VALIDACIONES 🔥)
        [HttpPost]
        public async Task<IActionResult> Crear(decimal monto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.UsuarioId == userId);

            if (cliente == null)
                return BadRequest("Cliente no encontrado");

            // ❌ VALIDACIÓN: cliente activo
            if (!cliente.Activo)
                ModelState.AddModelError("", "El cliente no está activo");

            // ❌ VALIDACIÓN: monto máximo
            if (monto > cliente.IngresosMensuales * 3)
                ModelState.AddModelError("", "Monto excede el límite permitido");

            if (!ModelState.IsValid)
                return View();

            var solicitud = new SolicitudCredito
            {
                ClienteId = cliente.Id,
                MontoSolicitado = monto,
                Estado = EstadoSolicitud.Pendiente
            };

            _context.Solicitudes.Add(solicitud);
            await _context.SaveChangesAsync();

            return RedirectToAction("MisSolicitudes");
        }
    }
}