#include <iostream>
#include <string>
#include <cstring>
#include <sys/types.h>
#include <sys/socket.h>
#include <netdb.h>
#include <unistd.h>

using namespace std;

int main() {
    const char* host = "example.com";
    const char* port = "80"; 

    addrinfo hints{};
    hints.ai_family = AF_UNSPEC;
    hints.ai_socktype = SOCK_STREAM;

    addrinfo* res = nullptr;
    if (getaddrinfo(host, port, &hints, &res) != 0) {
        std::cerr << "getaddrinfo failed\n";
        return 1;
    }

    int sock = socket(res->ai_family, res->ai_socktype, res->ai_protocol);
    if (sock < 0) {
        std::cerr << "socket failed\n";
        return 1;
    }

    if (connect(sock, res->ai_addr, res->ai_addrlen) != 0) {
        std::cerr << "connect failed\n";
        return 1;
    }
    freeaddrinfo(res);

    // HTTP: формируем запрос строго по формату HTTP/1.1
    string request =
        "GET / HTTP/1.1\r\n"
        "Host: example.com\r\n"
        "Connection: close\r\n"
        "\r\n";

    send(sock, request.c_str(), request.size(), 0);

    string response;
    char buf[4096];
    int n;
    while ((n = recv(sock, buf, sizeof(buf), 0)) > 0) {
        response.append(buf, n);
    }
    close(sock);

    // Ищем границу между заголовками и телом
    size_t headerEnd = response.find("\r\n\r\n");
    if (headerEnd == std::string::npos) {
        std::cerr << "Invalid HTTP response format\n";
        return 1;
    }

    // Отделяем заголовки от тела
    string headersPart = response.substr(0, headerEnd);
    string body = response.substr(headerEnd + 4);

    // Ищем первую строку (статус)
    size_t firstLineEnd = headersPart.find("\r\n");
    string statusLine = headersPart.substr(0, firstLineEnd);
    
    // Остальные заголовки
    string otherHeaders;
    if (firstLineEnd != std::string::npos) {
        otherHeaders = headersPart.substr(firstLineEnd + 2);
    }

    // Выводим результат
    cout << "STATUS LINE\n" << statusLine << "\n\n";
    cout << "HEADERS\n" << otherHeaders << "\n\n";
    cout << "BODY\n" << body << "\n";

    return 0;
}