using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlataformaCreditos.Data;
using PlataformaCreditos.Models;

namespace PlataformaCreditos.Controllers
{
    [Authorize(Roles = "Analista")]
    public class AnalistaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AnalistaController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 🔹 LISTA DE PENDIENTES
        public async Task<IActionResult> Index()
        {
            var pendientes = await _context.Solicitudes
                .Include(s => s.Cliente)
                .Where(s => s.Estado == EstadoSolicitud.Pendiente)
                .ToListAsync();

            return View(pendientes);
        }

        // 🔹 APROBAR
        public async Task<IActionResult> Aprobar(int id)
        {
            var solicitud = await _context.Solicitudes
                .Include(s => s.Cliente)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (solicitud == null)
                return NotFound();

            // ❌ No procesar si ya fue atendida
            if (solicitud.Estado != EstadoSolicitud.Pendiente)
                return BadRequest("La solicitud ya fue procesada");

            // ❌ Validación 5x ingresos
            if (solicitud.MontoSolicitado > solicitud.Cliente.IngresosMensuales * 5)
                return BadRequest("No se puede aprobar: excede 5x ingresos");

            solicitud.Estado = EstadoSolicitud.Aprobado;
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // 🔹 GET RECHAZAR
        public async Task<IActionResult> Rechazar(int id)
        {
            var solicitud = await _context.Solicitudes.FindAsync(id);

            if (solicitud == null)
                return NotFound();

            return View(solicitud);
        }

        // 🔹 POST RECHAZAR
        [HttpPost]
        public async Task<IActionResult> Rechazar(int id, string motivo)
        {
            var solicitud = await _context.Solicitudes.FindAsync(id);

            if (solicitud == null)
                return NotFound();

            if (solicitud.Estado != EstadoSolicitud.Pendiente)
                return BadRequest("La solicitud ya fue procesada");

            // ❌ Motivo obligatorio
            if (string.IsNullOrWhiteSpace(motivo))
            {
                ModelState.AddModelError("", "Debe ingresar un motivo");
                return View(solicitud);
            }

            solicitud.Estado = EstadoSolicitud.Rechazado;
            solicitud.MotivoRechazo = motivo;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}