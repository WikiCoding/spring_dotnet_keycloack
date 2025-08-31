package com.wikicoding.spring_keycloack_auth.controllers;

import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.security.access.prepost.PreAuthorize;

@RestController
public class DemoController {

    @GetMapping("/user/hello")
    public String userHello() {
        return "Hello USER!";
    }

    @GetMapping("/admin/hello")
    public String adminHello() {
        return "Hello ADMIN!";
    }

    @GetMapping("/public")
    public String publicEndpoint() {
        return "Hello World (no auth needed)";
    }
}

