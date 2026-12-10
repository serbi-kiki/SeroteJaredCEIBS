using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly AppDbContext _context;

    public BorrowersController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Borrowers
    public async Task<IActionResult> Index()
    {
        var borrowers = _context.Borrowers.Include(b => b.BorrowRecords);
        return View(await borrowers.OrderBy(b => b.FullName).ToListAsync());
    }

    // GET: Borrowers/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Borrowers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber))
        {
            ModelState.AddModelError(nameof(Borrower.IdNumber),
                "This ID number is already registered.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(borrower);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        return View(borrower);
    }

    // GET: Borrowers/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    // POST: Borrowers/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();

        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber && b.Id != borrower.Id))
        {
            ModelState.AddModelError(nameof(Borrower.IdNumber),
                "This ID number is already registered.");
        }

        if (ModelState.IsValid)
        {
            _context.Update(borrower);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        return View(borrower);
    }

    // GET: Borrowers/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);

        return borrower == null ? NotFound() : View(borrower);
    }

    // POST: Borrowers/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this borrower because they still have borrowing records.");
            return View("Delete", borrower);
        }

        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
