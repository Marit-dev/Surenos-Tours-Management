#!/usr/bin/env python3
"""Carga datos SINTÉTICOS para las evidencias de la Fase 07 (ver docs/evidence/dashboard-reports/README.md).

Solo usa la API pública del sistema (con sesión y CSRF), así que respeta todas las reglas de negocio.
Ejecutar únicamente contra una API conectada a una base temporal de evidencias, nunca a la permanente.
"""
import argparse, getpass, http.cookiejar, json, re, sys, urllib.error, urllib.parse, urllib.request
from datetime import date, datetime, timedelta, timezone

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("api", help="URL de una API loopback exclusiva de evidencias")
parser.add_argument("--database", required=True, help="Nombre único de la base temporal previamente verificada en la API")
args = parser.parse_args()
target = urllib.parse.urlsplit(args.api)
if (target.scheme != "http" or target.hostname not in ("localhost", "127.0.0.1")
        or target.port in (None, 5080, 5173) or target.path.rstrip("/") != "/api"
        or target.username or target.password or target.query or target.fragment
        or not re.fullmatch(r"SurenosTours_Phase07Evidence_[0-9a-f]{32}", args.database)):
    parser.error("Usa una API local exclusiva (puerto distinto de desarrollo) y una base nueva SurenosTours_Phase07Evidence_<GUID de 32 caracteres>.")
# This acknowledgement is a guard, not database discovery. The operator must verify the API's
# effective connection before starting it; no connection details are exposed through reporting.
API = args.api.rstrip("/")
DR = timezone(timedelta(hours=-4))
jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
token = None

def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(API + path, data=data, method=method, headers={"Accept": "application/json"})
    if body is not None: req.add_header("Content-Type", "application/json")
    if token and method != "GET": req.add_header("X-CSRF-TOKEN", token)
    try:
        with opener.open(req) as r:
            raw = r.read()
            return json.loads(raw) if raw else None
    except urllib.error.HTTPError as e:
        sys.exit(f"{method} {path} -> HTTP {e.code}. Carga detenida; revisar la API sin registrar credenciales.")

def csrf():
    global token
    token = call("GET", "/auth/csrf")["token"]

def at(day, hour, minute=0):
    return datetime.combine(day, datetime.min.time()).replace(hour=hour, minute=minute, tzinfo=DR).isoformat()

email = input("Correo del administrador de evidencias: ").strip()
password = getpass.getpass("Contraseña: ")
csrf(); call("POST", "/auth/login", {"email": email, "password": password}); csrf()
del password
if call("GET", "/services?page=1&pageSize=1")["totalCount"]:
    sys.exit("La base ya tiene servicios. Usa una base temporal vacía para las evidencias.")

today = datetime.now(DR).date()
first = today.replace(day=1)
def d(n): return first + timedelta(days=n)

customers = [call("POST", "/customers", {"firstName": f, "lastName": "Prueba", "phone": "000-000-0000"})["id"]
             for f in ["Ana", "Carlos", "Laura", "Pedro", "María", "Familia Johnson", "José", "Rosa"]]
drivers = [call("POST", "/drivers", {"firstName": f, "lastName": "Conductor Prueba", "phone": "000-000-0000", "licenseNumber": f"LIC-PRUEBA-{i}"})["id"]
           for i, f in enumerate(["Luis", "Ramón", "Julio", "Andrés"])]
vehicles = [call("POST", "/vehicles", {"licensePlate": f"PRB-00{i}", "description": desc, "capacity": cap})["id"]
            for i, (desc, cap) in enumerate([("Minibús de prueba", 15), ("Van de prueba", 10), ("SUV de prueba", 6), ("Autobús de prueba", 30)])]
categories = {n: call("POST", "/expense-categories", {"name": n})["id"] for n in ["Combustible", "Mantenimiento", "Peajes", "Lavado", "Seguros"]}

routes = [("Aeropuerto PUJ", "Hotel en Bávaro"), ("Cap Cana", "Muelle de Bayahíbe"), ("Hotel en Bávaro", "Santo Domingo"),
          ("La Romana", "Altos de Chavón"), ("Uvero Alto", "Aeropuerto PUJ"), ("Punta Cana", "Macao")]

def service(i, day, trip, amount, currency, hour):
    origin, dest = routes[i % len(routes)]
    drv, veh = drivers[i % len(drivers)], vehicles[i % len(vehicles)]
    legs = [{"legType": 1, "origin": origin, "destination": dest, "departureAt": at(day, hour), "arrivalAt": at(day, hour + 2), "driverId": drv, "vehicleId": veh}]
    if trip == 2:
        legs.append({"legType": 2, "origin": dest, "destination": origin, "departureAt": at(day + timedelta(days=2), hour), "arrivalAt": at(day + timedelta(days=2), hour + 2), "driverId": drv, "vehicleId": veh})
    return call("POST", "/services", {"customerId": customers[i % len(customers)], "tripType": trip, "passengerCount": 4,
                                       "agreedAmount": amount, "currency": currency, "legs": legs})

def confirm(s, due):
    return call("POST", f"/services/{s['id']}/confirm", {"rowVersion": s["rowVersion"], "dueDate": due.isoformat()})

def run_legs(s, complete=True):
    for leg in sorted(s["legs"], key=lambda l: l["legType"]):
        s = call("POST", f"/services/{s['id']}/legs/{leg['id']}/start", {"rowVersion": s["rowVersion"]})
        if not complete: return s
        s = call("POST", f"/services/{s['id']}/legs/{leg['id']}/complete", {"rowVersion": s["rowVersion"]})
    return s

def collect(s, amount, day, method=2):
    account = call("GET", f"/accounts-receivable/{s['accountReceivableId']}")
    call("POST", f"/accounts-receivable/{account['id']}/collections", {"amount": amount, "currency": account["currency"], "paymentMethod": method,
         "occurredAt": at(day, 15), "description": f"Cobro servicio {s['code']}", "rowVersion": account["rowVersion"]})

# Servicios del mes: completados, en proceso, confirmados, pendientes y uno cancelado.
done = [confirm(service(0, d(0), 2, 12000, 1, 8), d(10)), confirm(service(1, d(1), 1, 4500, 1, 9), d(1)), confirm(service(2, d(2), 1, 380, 2, 10), d(20))]
done = [run_legs(s) for s in done]
moving = run_legs(confirm(service(3, today, 1, 6800, 1, 6), today + timedelta(days=5)), complete=False)
upcoming = [confirm(service(4, today + timedelta(days=2), 2, 9500, 1, 8), today - timedelta(days=1)),
            confirm(service(5, today + timedelta(days=3), 1, 250, 2, 11), today + timedelta(days=10)),
            confirm(service(6, today + timedelta(days=5), 1, 3200, 1, 13), today + timedelta(days=12))]
pending = [service(7, today + timedelta(days=8), 1, 5400, 1, 9), service(0, today + timedelta(days=11), 2, 14500, 1, 7)]
cancelled = service(1, today + timedelta(days=6), 1, 2800, 1, 15)
call("POST", f"/services/{cancelled['id']}/cancel", {"rowVersion": cancelled["rowVersion"], "reason": "Cliente de prueba canceló el viaje"})

collect(done[0], 12000, d(1)); collect(done[1], 2000, d(2), 1); collect(done[2], 380, d(3), 3)
collect(moving, 3000, today); collect(upcoming[0], 1500, today)

def expense(amount, cat, day, text, currency=1):
    return call("POST", "/expenses", {"amount": amount, "currency": currency, "paymentMethod": 1, "occurredAt": at(day, 10),
                "description": text, "expenseCategoryId": categories[cat]})["movement"]
for amount, cat, n, text in [(3200, "Combustible", 0, "Combustible ruta Bávaro"), (1800, "Combustible", 2, "Combustible ruta Bayahíbe"),
                             (2400, "Mantenimiento", 1, "Cambio de aceite PRB-000"), (650, "Peajes", 2, "Peajes Autopista del Coral"),
                             (450, "Lavado", 3, "Lavado de flota"), (1200, "Combustible", 4, "Combustible ruta Santo Domingo")]:
    expense(amount, cat, min(d(n), today), text)
expense(40, "Peajes", min(d(3), today), "Peaje en dólares de prueba", 2)
voided = expense(999, "Mantenimiento", min(d(2), today), "Gasto registrado por error")
call("POST", f"/expenses/{voided['id']}/void", {"rowVersion": voided["rowVersion"], "reason": "Registro duplicado de prueba"})
call("POST", "/incomes", {"amount": 1500, "currency": 1, "paymentMethod": 1, "occurredAt": at(min(d(4), today), 12), "description": "Venta de excursión sin servicio"})

def payable(creditor, text, amount, currency, due, pay=None):
    account = call("POST", "/accounts-payable", {"creditorName": creditor, "description": text, "amount": amount, "currency": currency, "dueDate": due.isoformat()})["account"]
    if pay:
        call("POST", f"/accounts-payable/{account['id']}/payments", {"amount": pay, "currency": currency, "paymentMethod": 2, "occurredAt": at(min(d(3), today), 11),
             "description": f"Abono a {creditor}", "rowVersion": account["rowVersion"], "expenseCategoryId": categories["Mantenimiento"]})
payable("Taller de prueba", "Reparación de frenos", 8500, 1, today - timedelta(days=3), 2500)
payable("Aseguradora de prueba", "Póliza trimestral de flota", 15000, 1, today + timedelta(days=20))
payable("Proveedor de prueba", "Repuestos importados", 320, 2, today + timedelta(days=15), 120)

print("Datos sintéticos cargados: 10 servicios, cobros, gastos (uno anulado) y obligaciones en DOP y USD.")
