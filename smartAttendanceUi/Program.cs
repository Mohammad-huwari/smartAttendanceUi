using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// نفعل MVC (Controllers + Views)
builder.Services.AddControllersWithViews();

// نجهز HttpClient للاتصال مع الباك إند
builder.Services.AddHttpClient("BackendApi", client =>
{
    // نقرأ العنوان من appsettings.json → Backend:BaseUrl
    var baseUrl = builder.Configuration["Backend:BaseUrl"] ?? "https://localhost:7030/";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");


// الصفحة الرئيسية → Auth/Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();
