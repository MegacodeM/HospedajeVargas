"""Inicializa una habitación ficticia en la instalación privada mediante la API."""
from pathlib import Path
import requests

base = "https://localhost:8443/api/v1"
session = requests.Session()
session.trust_env = False
session.verify = "/etc/hv29-private/tls.crt"


def call(method, path, **kwargs):
    headers = {}
    if method != "GET":
        headers["X-CSRF-TOKEN"] = call("GET", "/auth/csrf")["requestToken"]
    response = session.request(method, base + path, headers=headers, timeout=30, **kwargs)
    response.raise_for_status()
    return response.json() if response.content else None


credentials = dict(line.split("=", 1) for line in
                   Path("/etc/hv29-private/bootstrap.env").read_text().splitlines())
call("POST", "/auth/login", json={"email": credentials["Identity__Bootstrap__Email"],
     "password": credentials["Identity__Bootstrap__Password"], "returnPath": "/"})
types = call("GET", "/admin/room-types")["items"]
kind = next((t for t in types if t["name"] == "Doble académica"), None)
if kind is None:
    kind = call("POST", "/admin/room-types", json={"name": "Doble académica",
                "description": "Habitación ficticia de demostración.", "capacity": 2})
if not any(r["typeId"] == kind["id"] for r in call("GET", "/admin/rates/base")["items"]):
    call("PUT", f"/admin/room-types/{kind['id']}/base-rate",
         json={"amount": "120.00", "expectedVersion": 0})
room = next((r for r in call("GET", "/admin/rooms")["items"] if r["number"] == "101"), None)
if room is None:
    room = call("POST", "/admin/rooms", json={"number": "101", "typeId": kind["id"],
                "capacity": 2, "initialCleaning": "LIMPIA", "inspectionConfirmed": True})
if not room["published"]:
    path = f"/admin/rooms/{room['id']}"
    with open("frontend/public/images/rooms/doble.webp", "rb") as photo:
        room = call("PUT", path + "/photo", data={"version": str(room["version"])},
                    files={"file": ("doble.webp", photo, "image/webp")})
    call("PUT", path + "/publication", json={"published": True, "version": room["version"]})
call("POST", "/auth/logout", json={})
assert any(r["id"] == room["id"] for r in call("GET", "/public/rooms")["items"])
print("Login ADMIN, tarifa, habitación publicada, logout y catálogo anónimo verificados.")
