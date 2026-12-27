using SocietyHub;

var app = Service.Create("billing");
app.Crud("dues", "dues", "resident_id,type,amount,due_date,status", owned: true);
app.Run("http://localhost:5002");
