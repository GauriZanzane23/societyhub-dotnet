using SocietyHub;

var app = Service.Create("security");
app.Crud("visitors", "visitors", "resident_id,visitor_name,visit_date,entry_time,purpose,amount,pay_mode", owned: true, residentCreates: true);
app.Crud("parking", "parking", "resident_id,slot_no,vehicle_no", owned: true);
app.Crud("staff", "staff", "name,job,phone");
app.Run("http://localhost:5004");
