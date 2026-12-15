"""Recupera las 24 fichas que acompañan a la 101 en la demo privada de Azure."""
from hashlib import sha256
from pathlib import Path
from urllib.parse import urlsplit
import requests

origin = "https://localhost:8443"
http = requests.Session()
http.trust_env = False
http.verify = "/etc/hv29-private/tls.crt"
groups = [
    ("Individual", 1, "110.00", [201, 102, 103, 104, 105]),
    ("Doble", 2, "160.00", [202, 203, 204, 205]),
    ("Matrimonial", 2, "180.00", range(301, 306)),
    ("Triple", 3, "220.00", range(401, 406)),
    ("Familiar", 4, "280.00", range(501, 506)),
]


def api(method, path, **options):
    headers = {}
    if method != "GET":
        headers["X-CSRF-TOKEN"] = api("GET", "/auth/csrf")["requestToken"]
    res = http.request(method, origin + "/api/v1" + path, headers=headers, timeout=30, **options)
    res.raise_for_status()
    return res.json() if res.content else None


def items(path):
    page = api("GET", path + "?page=1&pageSize=50")
    if len(page["items"]) != page["total"]:
        raise ValueError("Inventario superior al esperado; revisar antes de continuar.")
    return page["items"]


def restore():
    rooms = {r["number"]: r for r in items("/admin/rooms")}
    kinds = {k["name"]: k for k in items("/admin/room-types")}
    rates = {r["typeId"]: r for r in items("/admin/rates/base")}
    before = rooms["101"]
    assert before["published"] and before["photo"] and before["typeId"] == kinds["Doble académica"]["id"]
    expected_numbers = {"101"} | {str(n) for _, _, _, nums in groups for n in nums}
    assert set(rooms) <= expected_numbers
    for name, cap, rate, nums in groups:
        photo = Path("frontend/public/images/rooms") / (name.lower() + ".webp")
        assert photo.is_file()
        typ = kinds.get(name)
        if typ:
            assert typ["capacity"] == cap and typ["active"]
            if typ["id"] in rates:
                assert rates[typ["id"]]["amount"] == rate
        for number in nums:
            room = rooms.get(str(number))
            if room:
                assert typ and room["typeId"] == typ["id"] and room["capacity"] == cap
    for name, cap, rate, nums in groups:
        typ = kinds.get(name) or api("POST", "/admin/room-types", json={
            "name": name, "description": f"Tipo sintético {name} para demostración académica.", "capacity": cap})
        if typ["id"] not in rates:
            api("PUT", f"/admin/room-types/{typ['id']}/base-rate", json={"amount": rate, "expectedVersion": 0})
        photo = Path("frontend/public/images/rooms") / (name.lower() + ".webp")
        for number in nums:
            room = rooms.get(str(number)) or api("POST", "/admin/rooms", json={"number": str(number),
                "typeId": typ["id"], "capacity": cap, "initialCleaning": "LIMPIA", "inspectionConfirmed": True})
            path = f"/admin/rooms/{room['id']}"
            if not room.get("photo"):
                with photo.open("rb") as image:
                    room = api("PUT", path + "/photo", data={"version": str(room["version"])},
                               files={"file": (photo.name, image, "image/webp")})
            if not room["published"]:
                api("PUT", path + "/publication", json={"published": True, "version": room["version"]})
    after = {r["number"]: r for r in items("/admin/rooms")}
    assert set(after) == expected_numbers and after["101"] == before
    return {r["id"] for r in after.values()}


credentials = dict(line.split("=", 1) for line in Path("/etc/hv29-private/bootstrap.env").read_text().splitlines())
api("POST", "/auth/login", json={"email": credentials["Identity__Bootstrap__Email"],
    "password": credentials["Identity__Bootstrap__Password"], "returnPath": "/"})
try:
    expected = restore()
finally:
    api("POST", "/auth/logout", json={})
http.cookies.clear()
catalog = items("/public/rooms")
assert len(expected) == 25 and {r["id"] for r in catalog} == expected
photos = {}
for r in catalog:
    detail = api("GET", "/public/rooms/" + r["id"])
    path = detail["photo"]["url"]
    assert path == r["photo"]["url"] and path.startswith("/media/rooms/") and not urlsplit(path).netloc
    res = http.get(origin + path, timeout=30, allow_redirects=False)
    assert res.status_code == 200 and res.headers["Content-Type"].startswith("image/png")
    assert res.content.startswith(b"\x89PNG\r\n\x1a\n")
    photos[path] = sha256(res.content).digest()
assert len(photos) == 25 and len(set(photos.values())) == 5
print("Catálogo anónimo: 25 fichas, 25 fotos PNG accesibles, 5 fotografías distintas. 101 conservada.")
