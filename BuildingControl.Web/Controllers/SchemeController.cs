using BuildingControl.Web.Data;
using BuildingControl.Web.Models;
using BuildingControl.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BuildingControl.Web.Controllers
{
    [Authorize]
    public class SchemeController : Controller
    {
        private readonly SchemeConfigService _scheme;
        private readonly LiveValuesCache _cache;
        private readonly ActuatorStateCache _actuatorCache;
        private readonly ApplicationDbContext _db;      // нове поле

        public SchemeController(SchemeConfigService scheme, LiveValuesCache cache,
                                ActuatorStateCache actuatorCache, ApplicationDbContext db)  // новий параметр
        {
            _scheme = scheme;
            _cache = cache;
            _actuatorCache = actuatorCache;
            _db = db;                                    // новий рядок
        }

        public IActionResult Index()
        {
            ViewBag.Actuators = _scheme.GetActuators();
            IReadOnlyList<SensorView> sensors = _scheme.GetSensors();
            return View(sensors);
        }

        [HttpGet]
        public IActionResult Current()
        {
            return Json(_cache.GetAll());
        }

        [HttpGet]
        public IActionResult Actuators()
        {
            return Json(_actuatorCache.GetAll());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanSaveReadings")]
        public async Task<IActionResult> Save()
        {
            string userName = User.Identity?.Name ?? "unknown";

            foreach (var r in _cache.GetAll())
            {
                _db.SensorSamples.Add(new SensorSample
                {
                    Topic = r.Topic,
                    Value = ToDouble(r.Value),
                    Unit = r.Unit,
                    MeasuredAtUtc = r.MeasuredAtUtc,
                    SavedBy = userName
                });
            }
            await _db.SaveChangesAsync();
            return RedirectToAction("History");
        }

        public async Task<IActionResult> History()
        {
            var samples = await _db.SensorSamples
                .OrderByDescending(s => s.Id)
                .Take(50)
                .ToListAsync();

            return View(samples);
        }

        // У кеші Value має тип JsonElement: число (температура, вологість) або true/false (рух)
        private static double ToDouble(System.Text.Json.JsonElement value)
        {
            return value.ValueKind switch
            {
                System.Text.Json.JsonValueKind.Number => value.GetDouble(),
                System.Text.Json.JsonValueKind.True => 1,
                _ => 0
            };
        }
    }
}
