using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace QuanLyNhaHangMVC.Controllers;
public abstract class CoSoController:Controller
{
    protected int NhanVienId=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    protected IActionResult QuayLai(string? note=null)
    {
        if(note!=null)TempData["ThongBao"]=note;
        return Redirect(Request.Headers.Referer.ToString().StartsWith($"{Request.Scheme}://{Request.Host}",StringComparison.OrdinalIgnoreCase)? Request.Headers.Referer.ToString():"/");
    }
}
