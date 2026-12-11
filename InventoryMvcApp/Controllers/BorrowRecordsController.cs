using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly AppDbContext _context;

    public BorrowRecordsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: BorrowRecords
    public async Task<IActionResult> Index()
    {
        var records = _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
                .ThenInclude(e => e!.Category)
            .OrderBy(r => r.IsReturned)
            .ThenByDescending(r => r.BorrowDate)
            .ThenByDescending(r => r.Id);

        return View(await records.ToListAsync());
    }

    // GET: BorrowRecords/Create
    public IActionResult Create()
    {
        PopulateDropDowns();
        return View(new BorrowRecord { BorrowDate = DateTime.Today, Quantity = 1 });
    }

    // POST: BorrowRecords/Create
    // check the rules first, then save the record and deduct the stock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,BorrowerId,EquipmentId,Quantity,BorrowDate")] BorrowRecord record)
    {
        var equipment = await _context.Equipments
            .FirstOrDefaultAsync(e => e.Id == record.EquipmentId);

        if (equipment == null)
        {
            ModelState.AddModelError(string.Empty, "Please select a valid equipment item.");
        }
        else if (!equipment.IsOperational)
        {
            ModelState.AddModelError(string.Empty,
                $"\"{equipment.ItemName}\" is currently under repair and cannot be borrowed.");
        }
        else if (equipment.AvailableStock < record.Quantity)
        {
            ModelState.AddModelError(string.Empty,
                $"Insufficient stock for \"{equipment.ItemName}\". " +
                $"Only {equipment.AvailableStock} unit(s) available.");
        }

        if (ModelState.IsValid)
        {
            record.IsReturned = false;
            record.BorrowDate = DateTime.Today;

            // take the borrowed units out of the available stock
            equipment!.AvailableStock -= record.Quantity;

            _context.BorrowRecords.Add(record);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        PopulateDropDowns(record.BorrowerId, record.EquipmentId, record.Quantity);
        return View(record);
    }

    // POST: BorrowRecords/Return/5
    // put the returned units back into the available stock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null) return NotFound();

        if (!record.IsReturned)
        {
            record.IsReturned = true;

            if (record.Equipment != null)
            {
                record.Equipment.AvailableStock += record.Quantity;
            }

            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private void PopulateDropDowns(int? borrowerId = null, int? equipmentId = null, int? quantity = null)
    {
        ViewData["BorrowerId"] = new SelectList(
            _context.Borrowers.OrderBy(b => b.FullName), "Id", "FullName", borrowerId);

        ViewData["EquipmentList"] = _context.Equipments
            .Include(e => e.Category)
            .OrderBy(e => e.AssetTag)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = e.AssetTag + " - " + e.ItemName + " (available: " + e.AvailableStock + ")",
                Selected = equipmentId.HasValue && e.Id == equipmentId.Value
            })
            .ToList();

        ViewData["RequestedQuantity"] = quantity ?? 1;
    }
}
