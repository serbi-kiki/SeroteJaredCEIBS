using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.CategoryCount = await _context.Categories.CountAsync();
        ViewBag.EquipmentCount = await _context.Equipments.CountAsync();
        ViewBag.BorrowerCount = await _context.Borrowers.CountAsync();
        ViewBag.ActiveLoans = await _context.BorrowRecords.CountAsync(r => !r.IsReturned);
        ViewBag.TotalUnits = await _context.Equipments.SumAsync(e => (int?)e.AvailableStock) ?? 0;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
