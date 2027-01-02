package com.societyhub.notification;
import org.springframework.amqp.rabbit.annotation.*;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.boot.json.JsonParserFactory;
import org.springframework.mail.SimpleMailMessage;
import org.springframework.mail.javamail.JavaMailSender;
import org.springframework.web.client.RestClient;

@SpringBootApplication
public class NotificationApplication {
  private final JavaMailSender mail;
  private final String key;
  NotificationApplication(JavaMailSender mail, @Value("${notify.key}") String key) { this.mail = mail; this.key = key; }
  public static void main(String[] args) { SpringApplication.run(NotificationApplication.class, args); }

  @RabbitListener(queuesToDeclare = @Queue(value = "notifications", durable = "true"))
  void receive(String json) {
    var data = JsonParserFactory.getJsonParser().parseMap(json);
    String[] emails = RestClient.create().get()
        .uri("http://localhost:5001/internal/emails?id={id}", data.get("residentId"))
        .header("X-Key", key).retrieve().body(String[].class);
    for (String to : emails) {
      var message = new SimpleMailMessage();
      message.setTo(to);
      message.setSubject(String.valueOf(data.get("subject")));
      message.setText(String.valueOf(data.get("message")));
      mail.send(message);
      System.out.println("Email sent to " + to);
    }
  }
}