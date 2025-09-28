using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace smartAttendanceUi.Services.Api
{
    public class StudentsApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

        public StudentsApi(HttpClient http) => _http = http;

        // GET /api/students
        public async Task<List<StudentDto>> GetAllAsync(CancellationToken ct = default)
        {
            var list = await _http.GetFromJsonAsync<List<StudentDto>>("api/students", _json, ct);
            return list ?? new();
        }

        // GET /api/students/{id}
        public Task<StudentDto?> GetByIdAsync(int id, CancellationToken ct = default)
            => _http.GetFromJsonAsync<StudentDto>($"api/students/{id}", _json, ct);

        // PUT /api/students/{id}
        public async Task<bool> UpdateAsync(int id, StudentDto dto, CancellationToken ct = default)
        {
            var resp = await _http.PutAsJsonAsync($"api/students/{id}", dto, _json, ct);
            return resp.IsSuccessStatusCode;
        }

        // DELETE /api/students/{id}
        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var resp = await _http.DeleteAsync($"api/students/{id}", ct);
            return resp.IsSuccessStatusCode;
        }
    }

    // DTO مطابق لحقول الـ API الحالية
    public class StudentDto
    {
        public int StudentID { get; set; }
        public string? UniversityID { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? FaceID { get; set; }
        public bool? IsActive { get; set; }
    }
}
