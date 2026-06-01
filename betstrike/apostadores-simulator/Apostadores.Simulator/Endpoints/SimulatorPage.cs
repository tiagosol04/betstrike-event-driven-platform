namespace Apostadores.Simulator.Endpoints;

public static class SimulatorPage
{
    public const string Html = """
<!DOCTYPE html>
<html lang="pt">
<head>
    <meta charset="UTF-8">
    <title>BetStrike - Simulador de Apostadores</title>
    <style>
        body {
            font-family: Arial, sans-serif;
            background: #111827;
            color: #f9fafb;
            margin: 0;
            padding: 40px;
        }

        .card {
            max-width: 620px;
            margin: auto;
            background: #1f2937;
            padding: 28px;
            border-radius: 14px;
            box-shadow: 0 10px 30px rgba(0,0,0,.35);
        }

        h1 {
            margin-top: 0;
            color: #38bdf8;
        }

        h2 {
            margin-top: 0;
            color: #e5e7eb;
        }

        label {
            display: block;
            margin-bottom: 8px;
            font-weight: bold;
        }

        input {
            width: 100%;
            box-sizing: border-box;
            padding: 12px;
            font-size: 18px;
            border-radius: 8px;
            border: 1px solid #374151;
            margin-bottom: 16px;
        }

        button {
            width: 100%;
            padding: 14px;
            font-size: 18px;
            border: none;
            border-radius: 8px;
            background: #22c55e;
            color: white;
            cursor: pointer;
            font-weight: bold;
        }

        button:hover {
            background: #16a34a;
        }

        pre {
            background: #030712;
            padding: 16px;
            border-radius: 8px;
            overflow-x: auto;
            margin-top: 20px;
            min-height: 120px;
        }

        .small {
            color: #9ca3af;
            font-size: 14px;
            margin-top: 12px;
            line-height: 1.5;
        }

        .badge {
            display: inline-block;
            background: #374151;
            padding: 5px 9px;
            border-radius: 999px;
            margin-right: 6px;
            margin-top: 8px;
            font-size: 13px;
        }
    </style>
</head>
<body>
    <div class="card">
        <h1>BetStrike</h1>
        <h2>Simulador de Apostadores</h2>

        <label for="quantidade">Número de apostas a simular</label>
        <input id="quantidade" type="number" min="1" max="1000" value="25" />

        <button onclick="simular()">Simular apostas</button>

        <p class="small">
            Este simulador atua como cliente externo da plataforma.
            Usa apenas endpoints REST do gestor-apostas-api:
        </p>

        <div>
            <span class="badge">GET /api/jogos</span>
            <span class="badge">GET /api/Odds</span>
            <span class="badge">POST /api/apostas</span>
        </div>

        <pre id="resultado">A aguardar pedido...</pre>
    </div>

    <script>
        async function simular() {
            const quantidade = parseInt(document.getElementById('quantidade').value);

            const response = await fetch('/api/simulador/simular', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ quantidade })
            });

            const data = await response.json();
            document.getElementById('resultado').textContent = JSON.stringify(data, null, 2);
        }

        async function atualizarStatus() {
            try {
                const response = await fetch('/api/simulador/status');
                const data = await response.json();
                document.getElementById('resultado').textContent = JSON.stringify(data, null, 2);
            } catch {
                document.getElementById('resultado').textContent = 'Erro ao obter status.';
            }
        }

        setInterval(atualizarStatus, 5000);
    </script>
</body>
</html>
""";
}