using SocietyHub;

var app = Service.Create("community");
app.Crud("notices", "notices", "title,body");
app.Crud("events", "events", "title,event_date,venue");
app.Crud("complaints", "complaints", "resident_id,title,details,status", owned: true, residentCreates: true);
app.Crud("bookings", "bookings", "resident_id,facility,booking_date,slot", owned: true, residentCreates: true);
app.Run("http://localhost:5003");
