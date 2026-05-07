using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// UsersController, Admin rolüne açık kullanıcı ve rol yönetimi API endpointlerini içerir.
// Personel oluşturma, kullanıcı güncelleme ve aktiflik işlemleri burada dışa açılır.
[Authorize(Roles = RoleNames.Admin)]
[Route("api/users")]
public sealed class UsersController(IUserService userService) : VrsControllerBase
{
    // Tüm kullanıcıları rol bilgileriyle listeler.
    // Admin kullanıcı yönetimi ekranının API karşılığıdır.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> Get(CancellationToken cancellationToken)
        => Ok(await userService.GetUsersAsync(cancellationToken));

    // Sistemdeki rolleri salt okunur biçimde döndürür.
    // Kullanıcı oluşturma formunda rol seçimi için kullanılabilir.
    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> Roles(CancellationToken cancellationToken)
        => Ok(await userService.GetRolesAsync(cancellationToken));

    // Aktif iş emri olmayan ustaları döndürür.
    // İş emri atama ekranlarında uygun teknisyen seçimi için kullanılır.
    [HttpGet("available-technicians")]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> AvailableTechnicians(CancellationToken cancellationToken)
        => Ok(await userService.GetAvailableTechniciansAsync(cancellationToken));

    // Belirli kullanıcı detayını id ile döndürür.
    // Admin kullanıcı düzenleme senaryoları için kullanılır.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await userService.GetByIdAsync(id, cancellationToken));

    // Admin tarafından personel hesabı oluşturur.
    // Musteri rolü dışındaki çalışan rolleri için kullanılır.
    [HttpPost("create-employee")]
    public async Task<ActionResult<UserDto>> CreateEmployee(CreateEmployeeRequest request, CancellationToken cancellationToken)
        => Ok(await userService.CreateEmployeeAsync(request, cancellationToken));

    // Kullanıcı profil veya rol bilgisini günceller.
    // Admin yönetim ekranı ve API istemcileri tarafından kullanılabilir.
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserRequest request, CancellationToken cancellationToken)
        => Ok(await userService.UpdateAsync(id, request, cancellationToken));

    // Kullanıcıyı aktif hale getirir.
    // Admin panelindeki aktifleştirme işleminin API karşılığıdır.
    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, true, cancellationToken);
        return NoContent();
    }

    // Kullanıcıyı pasif hale getirir.
    // Admin panelindeki pasifleştirme işleminin API karşılığıdır.
    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, false, cancellationToken);
        return NoContent();
    }
}
