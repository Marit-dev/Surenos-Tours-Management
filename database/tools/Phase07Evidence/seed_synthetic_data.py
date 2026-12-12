#!/usr/bin/env python3
"""Carga datos SINTÉTICOS para las evidencias de la Fase 07 (ver docs/evidence/dashboard-reports/README.md).

Solo usa la API pública del sistema (con sesión y CSRF), así que respeta todas las reglas de negocio.
Ejecutar únicamente contra una API conectada a una base temporal de evidencias, nunca a la permanente.
"""
import argparse, getpass, http.cookiejar, json, re, ssl, sys, urllib.error, urllib.parse, urllib.request, uuid
from decimal import Decimal
from datetime import date, datetime, timedelta, timezone

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("api", help="URL de una API loopback exclusiva de evidencias")
parser.add_argument("--database", required=True, help="Nombre único de la base temporal previamente verificada en la API")
parser.add_argument("--profile", choices=("evidence", "presentation"), default="evidence")
parser.add_argument("--authorize-demo", action="store_true", help="Autorizar explícitamente la carga sintética")
parser.add_argument("--instance", help="GUID de instancia configurado por el procedimiento de preparación")
parser.add_argument("--ca-file", help="CA/certificado PEM local de confianza; nunca desactiva TLS")
parser.add_argument("--verify-only", action="store_true", help="Verificar la demostración existente sin crear ni modificar registros")
parser.add_argument("--allow-remote-demo", action="store_true", help="Autorizar expresamente la instancia académica HTTPS de Render, no una instalación empresarial")
parser.add_argument("--expected-origin", help="Origen HTTPS de Render confirmado por el operador, sin /api")
parser.add_argument("--anchor-date", default="2026-12-11", help="Fecha de presentación YYYY-MM-DD; conservarla también en --verify-only")
parser.add_argument("--staff-email", default="personal.demo@example.test", help="Correo sintético de la cuenta Administrative creada por el generador")
args = parser.parse_args()
target = urllib.parse.urlsplit(args.api)
presentation = args.profile == "presentation"
prefix = "SurenosTours_Demo_" if presentation else "SurenosTours_Phase07Evidence_"
remote_demo = (presentation and args.allow_remote_demo and target.scheme == "https"
    and target.hostname and target.hostname.endswith(".onrender.com") and target.port in (None,443)
    and args.expected_origin == f"https://{target.netloc}")
local_demo = target.hostname in ("localhost", "127.0.0.1") and target.port not in (None,5080,5173)
if (target.scheme not in ("http", "https") or not (local_demo or remote_demo) or target.path.rstrip("/") != "/api"
        or target.username or target.password or target.query or target.fragment
        or not (re.fullmatch(prefix + r"[0-9a-f]{32}", args.database) or (remote_demo and args.database == "db87223"))):
    parser.error("Usa una instancia sintética autorizada: base generada local o el origen Render confirmado para db87223.")
if presentation and (not args.authorize_demo or target.scheme != "https" or not args.instance):
    parser.error("La presentación exige HTTPS, --authorize-demo y --instance; nunca usar una base empresarial.")
if presentation:
    try: uuid.UUID(args.instance)
    except ValueError: parser.error("El identificador de instancia no es válido.")
try: anchor = date.fromisoformat(args.anchor_date)
except ValueError: parser.error("La fecha de presentación debe ser YYYY-MM-DD.")
if not re.fullmatch(r"[A-Za-z0-9._+-]+@example\.test",args.staff_email): parser.error("La cuenta de prueba debe pertenecer a example.test.")
period_start, period_end = anchor-timedelta(days=101),anchor+timedelta(days=20)
period_query = f"from={period_start.isoformat()}&to={period_end.isoformat()}"
# This acknowledgement is a guard, not database discovery. The operator must verify the API's
# effective connection before starting it; no connection details are exposed through reporting.
API = args.api.rstrip("/")
DR = timezone(timedelta(hours=-4))
jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar),
    urllib.request.HTTPSHandler(context=ssl.create_default_context(cafile=args.ca_file)))
token = None

def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(API + path, data=data, method=method, headers={"Accept": "application/json"})
    if body is not None: req.add_header("Content-Type", "application/json")
    if token and method != "GET": req.add_header("X-CSRF-TOKEN", token)
    try:
        with opener.open(req, timeout=30) as r:
            raw = r.read()
            return json.loads(raw) if raw else None
    except urllib.error.HTTPError as e:
        sys.exit(f"{method} {path} -> HTTP {e.code}. Carga detenida; revisar la API sin registrar credenciales.")
    except urllib.error.URLError:
        sys.exit(f"{method} {path}: conexión/TLS no confirmados. No se reintenta una escritura; comprobar el estado antes de continuar.")

def csrf():
    global token
    token = call("GET", "/auth/csrf")["token"]

def at(day, hour, minute=0):
    return datetime.combine(day, datetime.min.time()).replace(hour=hour, minute=minute, tzinfo=DR).isoformat()

def presentation_data():
    identity = call("GET", "/demo/identity")
    if (identity.get("databaseName") != args.database or identity.get("instanceId") != str(uuid.UUID(args.instance))
            or identity.get("syntheticOnly") is not True):
        sys.exit("La identidad efectiva de la API no coincide con la instancia y base de demostración autorizadas.")
    if args.verify_only:
        verify_presentation()
        return
    # Atomic, durable claim under the shared Operations lock; a partial run cannot be replayed.
    call("POST", "/demo/seed-claim", {})
    staff_password = getpass.getpass("Contraseña del usuario Administrative de demostración: ")
    call("POST", "/users", {"displayName":"Personal de demostración", "email":args.staff_email, "password":staff_password, "role":"Administrative"})
    del staff_password
    names = ["Clara", "Mateo", "Lucía", "Diego", "Valeria", "Tomás", "Elena", "Andrés", "Nora", "Bruno"]
    customers = [call("POST", "/customers", {"firstName": names[i % 10], "lastName": f"Demostración {i+1:02}",
        "phone": "000-000-0000", "email": f"cliente{i+1:02}@example.test"})["id"] for i in range(30)]
    drivers = [call("POST", "/drivers", {"firstName": names[i], "lastName": f"Conductor Demo {i+1:02}",
        "phone": "000-000-0000", "licenseNumber": f"DEMO-LIC-{i+1:03}"})["id"] for i in range(8)]
    vehicles = [call("POST", "/vehicles", {"licensePlate": f"DMO-{i+1:03}", "description": f"Vehículo de demostración {i+1:02}",
        "capacity": cap})["id"] for i, cap in enumerate([4, 6, 10, 12, 15, 18, 24, 30, 40, 50])]
    cats = [call("POST", "/expense-categories", {"name": name})["id"] for name in
        ["Combustible", "Mantenimiento", "Peajes", "Alimentación", "Limpieza de vehículos", "Seguros", "Servicios administrativos", "Otros gastos"]]
    routes = [("Aeropuerto de Punta Cana", "Bávaro"), ("Cap Cana", "Bayahíbe"), ("La Romana", "Santo Domingo"),
        ("Bávaro", "Miches"), ("Santo Domingo", "Aeropuerto de Punta Cana"), ("Bayahíbe", "Cap Cana")]
    services, account_rows, ledger = [], [], []
    period_services = 0
    for i in range(90):
        completed, confirmed, pending, moving = i < 50, 50 <= i < 65, 65 <= i < 75, 75 <= i < 80
        day = (period_start + timedelta(days=i*98//50)) if completed else (anchor + timedelta(days=i-49)) if confirmed else (anchor + timedelta(days=i-45)) if pending else anchor if moving else anchor-timedelta(days=87) + timedelta(days=(i-80)*7)
        period_services += period_start <= day <= period_end
        hour = 8 if not moving else max(0, datetime.now(DR).hour - 2)
        origin, destination = routes[i % len(routes)]
        assigned = completed or confirmed or moving
        leg = {"legType": 1, "origin": origin, "destination": destination, "departureAt": at(day,hour), "arrivalAt": at(day,hour+1)}
        if assigned: leg.update(driverId=drivers[i%8], vehicleId=vehicles[i%10])
        round_trip = i % 3 == 0 and not moving
        legs = [leg]
        if round_trip: legs.append({**leg, "legType": 2, "origin": destination, "destination": origin,
            "departureAt": at(day,hour+3), "arrivalAt": at(day,hour+4)})
        currency = 2 if i % 4 == 0 else 1
        cents = (8000 + i*713) if currency == 2 else (250000 + (i*31750)%1600000)
        service = call("POST", "/services", {"customerId": customers[i%30], "tripType": 2 if round_trip else 1,
            "passengerCount": 1+i%4, "agreedAmount": cents/100, "currency": currency, "legs": legs})
        if assigned:
            service = call("POST", f"/services/{service['id']}/confirm", {"rowVersion": service['rowVersion'], "dueDate": (day+timedelta(days=5)).isoformat()})
            if completed or moving:
                for leg_item in service['legs']:
                    service = call("POST", f"/services/{service['id']}/legs/{leg_item['id']}/start", {"rowVersion": service['rowVersion']})
                    if moving: break
                    service = call("POST", f"/services/{service['id']}/legs/{leg_item['id']}/complete", {"rowVersion": service['rowVersion']})
            account = call("GET", f"/accounts-receivable/{service['accountReceivableId']}")
            paid_cents = 0 if i%3 == 0 else cents*4//10 if i%3 == 1 else cents
            if paid_cents:
                response = call("POST", f"/accounts-receivable/{account['id']}/collections", {"amount": paid_cents/100,
                    "currency": currency, "paymentMethod": 1+i%4, "occurredAt": at(min(day,anchor-timedelta(days=1)),16),
                    "description": f"Cobro de demostración {i+1:03}", "rowVersion": account['rowVersion']})
                ledger.append(("income", response['movement']))
            account_rows.append(("receivables", account['id']))
        elif not pending:
            service = call("POST", f"/services/{service['id']}/cancel", {"rowVersion":service['rowVersion'], "reason":"Cancelación sintética de demostración"})
        services.append(service)
    for i in range(15):
        movement = call("POST", "/incomes", {"amount": 25+i*3.25 if i%4==0 else 1200+i*42.5, "currency":2 if i%4==0 else 1,
            "paymentMethod":1+i%4, "occurredAt":at(period_start+timedelta(days=1+i*7),12), "description":f"Ingreso independiente de demostración {i+1:02}"})['movement']
        if i==13: movement=call("POST",f"/incomes/{movement['id']}/void",{"rowVersion":movement['rowVersion'],"reason":"Corrección sintética de demostración"})['movement']
        ledger.append(("income",movement))
    for i in range(60):
        related = services[i%50] if i%2==0 else None
        currency = related['currency'] if related else 2 if i%5==0 else 1
        movement=call("POST","/expenses",{"amount":12+i*1.25 if currency==2 else 300+i*137.25,"currency":currency,
            "expenseCategoryId":cats[i%8],"paymentMethod":1+i%4,"occurredAt":at(period_start+timedelta(days=i*100//60),11),
            "description":f"Gasto operativo de demostración {i+1:02}","transportServiceId":related['id'] if related else None})['movement']
        if i in (7,29,53): movement=call("POST",f"/expenses/{movement['id']}/void",{"rowVersion":movement['rowVersion'],"reason":"Ajuste sintético de demostración"})['movement']
        ledger.append(("expense",movement))
    for i in range(20):
        currency=2 if i%4==0 else 1
        cents=32000+i*1100 if currency==2 else 500000+i*47500
        day=period_start+timedelta(days=4+i*5)
        account=call("POST","/accounts-payable",{"creditorName":f"Proveedor demostración {i+1:02}","description":f"Obligación sintética {i+1:02}",
            "amount":cents/100,"currency":currency,"dueDate":(day+timedelta(days=25) if i<15 else anchor+timedelta(days=i)).isoformat()})['account']
        paid=0 if i%3==0 else cents*4//10 if i%3==1 else cents
        if paid:
            response=call("POST",f"/accounts-payable/{account['id']}/payments",{"amount":paid/100,"currency":currency,"rowVersion":account['rowVersion'],
                "expenseCategoryId":cats[i%8],"paymentMethod":2,"occurredAt":at(min(day+timedelta(days=5),anchor-timedelta(days=1)),14),"description":f"Pago de demostración {i+1:02}"})
            ledger.append(("expense",response['movement']))
        account_rows.append(("payables",account['id']))
    summary=call("GET","/dashboard/summary?"+period_query)
    balances={currency:{'receivables':Decimal(0),'payables':Decimal(0)} for currency in (1,2)}
    for kind, identifier in account_rows:
        account=call("GET",f"/accounts-{'receivable' if kind=='receivables' else 'payable'}/{identifier}")
        balances[account['currency']][kind]+=Decimal(str(account['outstandingBalance']))
    for finance in summary['finance']:
        currency=finance['currency']
        expected={kind:sum((Decimal(str(m['amount'])) for k,m in ledger if k==kind and m['currency']==currency and not m['isVoided']),Decimal(0)) for kind in ('income','expense')}
        assert Decimal(str(finance['income']))==expected['income'] and Decimal(str(finance['expense']))==expected['expense']
        assert Decimal(str(finance['netCashFlow']))==expected['income']-expected['expense']
        assert Decimal(str(finance['receivableOutstanding']))==balances[currency]['receivables']
        assert Decimal(str(finance['payableOutstanding']))==balances[currency]['payables']
    counts={path:call("GET",f"/{path}?page=1&pageSize=1")['totalCount'] for path in
        ('customers','drivers','vehicles','services','expense-categories','incomes','expenses','accounts-receivable','accounts-payable')}
    assert [counts[k] for k in ('customers','drivers','vehicles','services','expense-categories','accounts-payable')]==[30,8,10,90,8,20]
    assert summary['operations']['periodServices']==period_services
    print(json.dumps({'syntheticOnly':True,'database':args.database,'counts':counts,'verifiedFinance':summary['finance'],'operations':summary['operations']},ensure_ascii=False))
    call("POST","/auth/logout",{})

def verify_presentation():
    def all_rows(path):
        result=call('GET',f'/{path}?page=1&pageSize=100')
        rows=result['items']
        for page in range(2,(result['totalCount']+99)//100+1): rows+=call('GET',f'/{path}?page={page}&pageSize=100')['items']
        assert len(rows)==result['totalCount']
        return rows
    resources={path:all_rows(path) for path in ('customers','drivers','vehicles','services','expense-categories','incomes','expenses','accounts-receivable','accounts-payable')}
    counts={key:len(rows) for key,rows in resources.items()}
    assert [counts[k] for k in ('customers','drivers','vehicles','services','expense-categories','accounts-payable')]==[30,8,10,90,8,20]
    summary=call('GET','/dashboard/summary?'+period_query)
    expected_period=sum(period_start<=datetime.fromisoformat(next(leg['departureAt'] for leg in row['legs'] if leg['legType']==1)).astimezone(DR).date()<=period_end for row in resources['services'])
    assert summary['operations']['periodServices']==expected_period
    for finance in summary['finance']:
        currency=finance['currency']
        for key,resource in (('income','incomes'),('expense','expenses')):
            expected=sum((Decimal(str(row['amount'])) for row in resources[resource] if row['currency']==currency and not row['isVoided'] and period_start<=datetime.fromisoformat(row['occurredAt']).astimezone(DR).date()<=period_end),Decimal(0))
            assert Decimal(str(finance[key]))==expected
        assert Decimal(str(finance['netCashFlow']))==Decimal(str(finance['income']))-Decimal(str(finance['expense']))
        for key,resource in (('receivableOutstanding','accounts-receivable'),('payableOutstanding','accounts-payable')):
            expected=sum((Decimal(str(row['outstandingBalance'])) for row in resources[resource] if row['currency']==currency and not row['isVoided']),Decimal(0))
            assert Decimal(str(finance[key]))==expected
        cash=call('GET',f'/reports/cash-flow?currency={currency}&{period_query}&pageSize=1')
        assert all(Decimal(str(cash[key]))==Decimal(str(finance[key])) for key in ('income','expense','netCashFlow'))
    for path in ('services?'+period_query,'accounts-receivable','accounts-payable'):
        join='&' if '?' in path else '?'
        first=call('GET','/reports/'+path+join+'pageSize=1&page=1')
        second=call('GET','/reports/'+path+join+'pageSize=1&page=2')
        assert first['totalCount']==second['totalCount'] and first['totals']==second['totals']
    states={state:sum(row['status']==state for row in resources['services']) for state in (1,2,3,4,5)}
    assert states=={1:10,2:15,3:5,4:50,5:10}
    print(json.dumps({'verified':True,'syntheticOnly':True,'counts':counts,'serviceStates':states,'operations':summary['operations'],'finance':summary['finance']},ensure_ascii=False))
    call('POST','/auth/logout',{})

email = input("Correo del administrador de evidencias: ").strip()
password = getpass.getpass("Contraseña: ")
csrf(); call("POST", "/auth/login", {"email": email, "password": password}); csrf()
del password
if presentation:
    presentation_data()
    sys.exit(0)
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
