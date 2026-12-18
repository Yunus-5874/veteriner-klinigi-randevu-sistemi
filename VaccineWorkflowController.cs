using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    public abstract class VaccineWorkflowController : Controller
    {
        protected readonly ApplicationDbContext Db;

        protected VaccineWorkflowController(
            ApplicationDbContext db)
        {
            Db = db;
        }

        protected async Task<bool> SaveAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                await Db.SaveChangesAsync(cancellationToken);

                return true;
            }
            catch (DbUpdateException ex)
                when (VaccineWorkflow.IsConflict(ex))
            {
                TempData["ErrorMessage"] =
                    "Kayıt başka bir işlemle değişti. " +
                    "Sayfayı yenileyip tekrar deneyin.";

                return false;
            }
        }
    }
}