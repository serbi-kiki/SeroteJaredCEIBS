using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly AppDbContext _context;

    public EquipmentsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Equipments
    // searchString = search box, categoryId = selected category
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            query = query.Where(e => e.ItemName.Contains(searchString)
                                  || e.AssetTag.Contains(searchString));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(),
            "Id", "Name", categoryId);
        ViewBag.CurrentSearch = searchString;

        return View(await query.OrderBy(e => e.AssetTag).ToListAsync());
    }

    // GET: Equipments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
                .ThenInclude(r => r.Borrower)
            .FirstOrDefaultAsync(e => e.Id == id);

        return equipment == null ? NotFound() : View(equipment);
    }

    // GET: Equipments/Create
    public IActionResult Create()
    {
        ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name");
        return View(new Equipment { DateAcquired = DateTime.Today, IsOperational = true });
    }

    // POST: Equipments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        // a new item is fully available at the start
        equipment.AvailableStock = equipment.TotalQuantity;

        if (await _context.Equipments.AnyAsync(e => e.AssetTag == equipment.AssetTag))
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag),
                "This asset tag is already registered to another equipment item.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(equipment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    // GET: Equipments/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();

        ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    // POST: Equipments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();

        if (await _context.Equipments.AnyAsync(e => e.AssetTag == equipment.AssetTag && e.Id != equipment.Id))
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag),
                "This asset tag is already registered to another equipment item.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(equipment);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await EquipmentExists(equipment.Id)) return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    // GET: Equipments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);

        return equipment == null ? NotFound() : View(equipment);
    }

    // POST: Equipments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this equipment because it already has borrowing history.");
            return View("Delete", equipment);
        }

        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> EquipmentExists(int id)
    {
        return await _context.Equipments.AnyAsync(e => e.Id == id);
    }
}
