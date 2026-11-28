"""Servidor SMTP mínimo de prueba (solo localhost). Guarda cada mensaje en un .eml."""
import os, socket, socketserver, sys, time

CARPETA = sys.argv[1]
PUERTO = int(sys.argv[2]) if len(sys.argv) > 2 else 2525
os.makedirs(CARPETA, exist_ok=True)


class Manejador(socketserver.StreamRequestHandler):
    def enviar(self, linea):
        self.wfile.write((linea + "\r\n").encode())

    def handle(self):
        self.enviar("220 localhost SMTP de prueba")
        datos, en_datos, auth_login = [], False, 0
        while True:
            raw = self.rfile.readline()
            if not raw:
                return
            linea = raw.decode(errors="replace").rstrip("\r\n")
            if en_datos:
                if linea == ".":
                    nombre = os.path.join(CARPETA, f"{time.time_ns()}.eml")
                    with open(nombre, "w", encoding="utf-8") as f:
                        f.write("\n".join(l[1:] if l.startswith("..") else l for l in datos))
                    datos, en_datos = [], False
                    self.enviar("250 OK guardado")
                else:
                    datos.append(linea)
                continue
            if auth_login:
                auth_login -= 1
                self.enviar("334 UGFzc3dvcmQ6" if auth_login else "235 Autenticado")
                continue
            cmd = linea.upper()
            if cmd.startswith("EHLO"):
                self.enviar("250-localhost")
                self.enviar("250-AUTH PLAIN LOGIN")
                self.enviar("250 8BITMIME")
            elif cmd.startswith("HELO"):
                self.enviar("250 localhost")
            elif cmd.startswith("AUTH PLAIN"):
                self.enviar("235 Autenticado" if len(linea.split()) > 2 else "334 ")
                if len(linea.split()) == 2:
                    self.rfile.readline()
                    self.enviar("235 Autenticado")
            elif cmd.startswith("AUTH LOGIN"):
                auth_login = 2
                self.enviar("334 VXNlcm5hbWU6")
            elif cmd.startswith(("MAIL FROM", "RCPT TO", "RSET", "NOOP")):
                self.enviar("250 OK")
            elif cmd == "DATA":
                en_datos = True
                self.enviar("354 Fin con .")
            elif cmd == "QUIT":
                self.enviar("221 Adios")
                return
            else:
                self.enviar("250 OK")


class Servidor(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True


print(f"SMTP de prueba escuchando en 127.0.0.1:{PUERTO}", flush=True)
Servidor(("127.0.0.1", PUERTO), Manejador).serve_forever()
