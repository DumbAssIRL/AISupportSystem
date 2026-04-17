using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

//1 Раздел: cервисы

//отображения веб страниц
builder.Services.AddRazorPages();

//обработка API запросов
builder.Services.AddControllers();

// Запросы в Ollama
builder.Services.AddHttpClient();
 
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
       .AllowAnyMethod()
       .AllowAnyHeader();
    });
});

var app = builder.Build();

//2 Раздел: Обработка Запросов

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseCors("AllowAll");

app.UseAuthorization();

// Маппинг
app.MapRazorPages();   
app.MapControllers();   

app.Run();