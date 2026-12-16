#!/usr/bin/env python3
"""Create the Experiencia Futbol RADIUS settings; never print the shared secret."""

import getpass
import json
import os
from pathlib import Path


TARGET = Path("/etc/strongswan.d/ef-radius.conf")


def render_config(secret: str) -> str:
    if not secret or any(char in secret for char in "\r\n\x00"):
        raise ValueError("El secreto no puede estar vacío ni contener saltos de línea o NUL.")
    return """charon {
    plugins {
        eap-radius {
            servers {
                ef-nps {
                    address = 192.168.200.5
                    port = 1812
                    source = 192.168.200.6
                    nas_identifier = EF-VPN-Linux
                    sockets = 5
                    secret = %s
                }
            }
        }
    }
}
""" % json.dumps(secret, ensure_ascii=False)


def main() -> None:
    if os.geteuid() != 0:
        raise SystemExit("Ejecutar con sudo python3.")
    if TARGET.exists():
        raise SystemExit(f"{TARGET} ya existe; no se modificó. Revisar antes de repetir.")
    # Fail before prompting if there is no controlling terminal. getpass must
    # never fall back to reading a shared secret from a pasted command/script.
    with open("/dev/tty", "w", encoding="utf-8") as terminal:
        secret = getpass.getpass("Secreto RADIUS de EF-VPN-Linux: ", stream=terminal)
        confirmation = getpass.getpass("Repetir el mismo secreto: ", stream=terminal)
    if secret != confirmation:
        raise SystemExit("Los secretos no coinciden; no se creó el archivo.")
    config = render_config(secret)
    os.umask(0o077)
    with TARGET.open("x", encoding="utf-8") as config_file:
        config_file.write(config)
    print(f"Configuración guardada en {TARGET}, modo 600. El secreto no se muestra.")


if __name__ == "__main__":
    main()
