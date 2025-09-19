using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Data.Common;

namespace MyApp
{
    public class Programa
    {
        static string arquivo = "data.json";

        public class Paciente
        {
            public int? Id { get; set; }
            public string? Nome { get; set; }
            public string? Telefone { get; set; }
            public int? Idade { get; set; }
        }
        static void DataJson()
        {
            if (!File.Exists(arquivo))
            {
                Console.WriteLine("Arquivo nao encontrado! Criando...");

                var newData = new List<Paciente>();
                string json = JsonSerializer.Serialize(newData, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(arquivo, json);
            }
        }

        static string? n, t, i;
        static void Cadastrar()
        {
            Console.WriteLine("\n--- Cadastro de Pacientes ---\n");
            string conteudo = File.ReadAllText(arquivo);
            var pacientes = JsonSerializer.Deserialize<List<Paciente>>(conteudo) ?? new List<Paciente>();

            int? idCounter = pacientes.Count;

            while (true)
            {
                // === NOME ===
                Console.Write("\nDigite o nome ou 'sair' para encerrar o registro: ");
                n = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(n) || n.Length > 30)
                {
                    Console.WriteLine("Nome nao pode conter mais de 30 caracteres ou ser nulo!");
                    continue;
                }

                if (n.Equals("sair", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Saindo...");
                    break;
                }

                // === TELEFONE ===

                while (true) //while para persistir a verificacao de telefone enquanto nao for correta, e assim nao resetar o loop de cadastro inteiro
                {
                    Console.Write("Digite o telefone: ");
                    t = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(t) || t.Length != 11 || !t.All(char.IsDigit))
                    {
                        Console.WriteLine("Telefone deve conter apenas digitos(11 digitos)!");
                        continue;
                    }
                    break;
                }

                // === IDADE ===

                int idade;

                while (true)
                {
                    Console.Write("Digite a idade: ");
                    i = Console.ReadLine();

                    if (!int.TryParse(i, out idade) || string.IsNullOrWhiteSpace(i) || idade < 0 || idade > 110)
                    {
                        Console.WriteLine("Idade deve estar entre 0 e 110 anos.");
                        continue;
                    }
                    break;
                }

                // CRIACAO DE PACIENTE

                var novoPaciente = new Paciente
                {
                    Id = idCounter++,
                    Nome = n,
                    Telefone = t,
                    Idade = idade,
                };

                pacientes.Add(novoPaciente);

                string json = JsonSerializer.Serialize(pacientes, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(arquivo, json);

                Console.WriteLine("Paciente salvo no banco de dados!");
            }
        }
        static void Estatisticas()
        {
            //Exibindo o total de pacientes cadastrados no sistema
            Console.WriteLine("\n--- Estatisticas de Pacientes ---\n");
            string conteudo = File.ReadAllText(arquivo);
            var pacientes = JsonSerializer.Deserialize<List<Paciente>>(conteudo) ?? new List<Paciente>();
            Console.WriteLine($"Pacientes cadastrados: {pacientes.Count}");

            //Idade media dos pacientes
            pacientes = pacientes.OrderBy(paciente => paciente.Idade).ToList();
            double? idadeMedia = pacientes.Average(i => i.Idade);

            Console.WriteLine("Idade media dos pacientes: " + JsonSerializer.Serialize(idadeMedia, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"(Mais novo) Nome: {pacientes.First().Nome} Idade: {pacientes.First().Idade}");
            Console.WriteLine($"(Mais velho) Nome: {pacientes.Last().Nome} Idade: {pacientes.Last().Idade}\n");

        }
        //Implementando Fuzzy Search (aprendizado)
        public static int FuzzySearch(string s, string t)
        {
            if (string.IsNullOrEmpty(s))
                return t.Length;

            if (string.IsNullOrEmpty(t))
                return s.Length;

            int[,] d = new int[s.Length + 1, t.Length + 1];

            for (int i = 0; i <= s.Length; d[i, 0] = i++) { }
            for (int j = 0; j <= t.Length; d[0, j] = j++) { }

            for (int i = 1; i <= s.Length; i++)
            {
                for (int j = 1; j <= t.Length; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;

                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            }
            return d[s.Length, t.Length];
        }

        static void Buscar()
        {
            Console.WriteLine("\n--- Busca de Pacientes ---\n");

            string conteudo = File.ReadAllText(arquivo);
            var pacientes = JsonSerializer.Deserialize<List<Paciente>>(conteudo) ?? new List<Paciente>();
            Console.Write("Pesquisar nome: \n");
            string? busca = Console.ReadLine();

            var resultadoBusca = pacientes.Select(paciente => new { Nome = paciente, Score = FuzzySearch(paciente.Nome ?? "", busca ?? "") }).OrderBy(x => x.Score);

            bool encontrou = false;

            foreach (var r in resultadoBusca.Take(3)) //Faz a busca com limite de 3 resultados
            {
                if (r.Score <= 2)
                {
                    Console.Write($"Paciente encontrado: {r.Nome.Nome} \nDistância de busca: Busca proxima({r.Score})\n");
                    encontrou = true;
                }
                else if (r.Score <= 10)
                {
                    Console.Write($"\nBusca imprecisa! Paciente encontrado: {r.Nome.Nome} \nDistância de busca: Proximo, mas pode ser erro({r.Score})\n");
                    encontrou = true;
                }
            }

            if (!encontrou)
            {
                Console.WriteLine("Nenhum resultado encontrado!");
            }

        }

        static void Listar()
        {
            string conteudo = File.ReadAllText(arquivo);
            var pacientes = JsonSerializer.Deserialize<List<Paciente>>(conteudo) ?? new List<Paciente>();

            if (pacientes != null && pacientes.Any())
            {
                Console.WriteLine("\n--- Lista de Pacientes ---\n");

                // Cabeçalho da tabela
                Console.WriteLine("{0,-5} {1,-20} {2,-15} {3,5}", "Id", "Nome", "Telefone", "Idade");
                Console.WriteLine(new string('-', 50));

                // Linhas da tabela
                foreach (var p in pacientes)
                {
                    Console.WriteLine("{0,-5} {1,-20} {2,-15} {3,5}", p.Id, p.Nome, p.Telefone, p.Idade);
                }
                Console.WriteLine(new string('-', 50));
            }

            else
            {
                Console.WriteLine("Nenhum paciente encontrado encontrado!");
            }
        }

        static void Remover() { }

        public static void Main()
        {
            while (true)
            {
                DataJson();
                Console.WriteLine("\n=== MENU CLINICA VIDA+ ===\n");
                Console.WriteLine("1. Cadastrar paciente");
                Console.WriteLine("2. Ver estatisticas");
                Console.WriteLine("3. Buscar paciente");
                Console.WriteLine("4. Listar todos os pacientes");
                Console.WriteLine("5. Sair\n");
                Console.WriteLine("Selecione uma opcao: ");
                string? opc = Console.ReadLine();

                switch (opc)
                {
                    case "1":
                        Cadastrar();
                        break;
                    case "2":
                        Estatisticas();
                        break;
                    case "3":
                        Buscar();
                        break;
                    case "4":
                        Listar();
                        break;
                    case "5":
                        Console.WriteLine("Saindo...");
                        return;
                    default:
                        Console.WriteLine("Opcao invalida!");
                        break;
                }
            }
        }
    }
}