using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Protocolo
{
    // Modelo del mensaje que viaja del cliente al servidor
    public class Pedido
    {
        // Operacion solicitada, por ejemplo INGRESO o CALCULO
        public string Comando { get; set; }
        // Valores que necesita la operacion
        public string[] Parametros { get; set; }

        // Arma un Pedido a partir del texto recibido por la red
        public static Pedido Procesar(string mensaje)
        {
            // Las palabras vienen separadas por espacios
            var partes = mensaje.Split(' ');
            return new Pedido
            {
                // La primera palabra es el comando, en mayusculas
                Comando = partes[0].ToUpper(),
                // Lo que sigue son los parametros
                Parametros = partes.Skip(1).ToArray()
            };
        }

        // Convierte el pedido en el texto que se manda por la red
        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}";
        }
    }

    // Modelo del mensaje que el servidor devuelve al cliente
    public class Respuesta
    {
        // OK si la operacion funciono y NOK si fallo
        public string Estado { get; set; }
        // Texto o dato que acompana al estado
        public string Mensaje { get; set; }

        // Convierte la respuesta en el texto que se manda por la red
        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }
    }

    // Concentra las reglas de comunicacion entre cliente y servidor
    public class Protocolo
    {
        // Cantidad de calculos hechos por cada cliente, segun su direccion
        private static Dictionary<string, int> consultasPorCliente
            = new Dictionary<string, int>();

        // Lado cliente: manda el pedido y devuelve lo que contesta el servidor
        public static Respuesta HazOperacion(Pedido pedido, NetworkStream flujo)
        {
            // Pasa el pedido a bytes y lo envia
            byte[] datosEnvio = Encoding.UTF8.GetBytes(pedido.ToString());
            flujo.Write(datosEnvio, 0, datosEnvio.Length);

            // Lee los bytes de la respuesta
            byte[] datosRecibidos = new byte[1024];
            int cantidad = flujo.Read(datosRecibidos, 0, datosRecibidos.Length);
            string texto = Encoding.UTF8.GetString(datosRecibidos, 0, cantidad);

            // La primera palabra es el estado y el resto es el mensaje
            string[] palabras = texto.Split(' ');
            return new Respuesta
            {
                Estado = palabras[0],
                Mensaje = string.Join(" ", palabras.Skip(1))
            };
        }

        // Lado servidor: decide que contestar segun el comando del pedido
        public static Respuesta ResolverPedido(Pedido pedido, string direccionCliente)
        {
            // Si el comando no existe se contesta con error
            Respuesta respuesta = new Respuesta
            { Estado = "NOK", Mensaje = "Comando no reconocido" };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    // Valida el usuario y la contraseña recibidos
                    if (pedido.Parametros.Length == 2 &&
                        pedido.Parametros[0] == "root" &&
                        pedido.Parametros[1] == "admin20")
                    {
                        // Aunque los datos sean correctos, el acceso se decide al azar
                        respuesta = new Random().Next(2) == 0
                            ? new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = "ACCESO_CONCEDIDO"
                            }
                            : new Respuesta
                            {
                                Estado = "NOK",
                                Mensaje = "ACCESO_NEGADO"
                            };
                    }
                    else
                    {
                        respuesta.Mensaje = "ACCESO_NEGADO";
                    }
                    break;

                case "CALCULO":
                    // Espera modelo, marca y placa
                    if (pedido.Parametros.Length == 3)
                    {
                        string modelo = pedido.Parametros[0];
                        string marca = pedido.Parametros[1];
                        string placa = pedido.Parametros[2];
                        if (PlacaValida(placa))
                        {
                            // Obtiene el dia sin circulacion y suma la consulta
                            byte diaRestringido = DiaSegunPlaca(placa);
                            respuesta = new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = $"{placa} {diaRestringido}"
                            };
                            SumarConsulta(direccionCliente);
                        }
                        else
                        {
                            respuesta.Mensaje = "Placa no válida";
                        }
                    }
                    break;

                case "CONTADOR":
                    // Responde cuantos calculos hizo este cliente
                    if (consultasPorCliente.ContainsKey(direccionCliente))
                    {
                        respuesta = new Respuesta
                        {
                            Estado = "OK",
                            Mensaje = consultasPorCliente[direccionCliente].ToString()
                        };
                    }
                    else
                    {
                        respuesta.Mensaje = "No hay solicitudes previas";
                    }
                    break;
            }

            return respuesta;
        }

        // Una placa valida son tres letras mayusculas y cuatro numeros
        private static bool PlacaValida(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        // Cada bit representa un dia, segun el ultimo digito de la placa
        private static byte DiaSegunPlaca(string placa)
        {
            // El ultimo digito esta en la posicion 6
            int ultimoDigito = int.Parse(placa.Substring(6, 1));
            switch (ultimoDigito)
            {
                case 1:
                case 2:
                    return 0b00100000; // Lunes
                case 3:
                case 4:
                    return 0b00010000; // Martes
                case 5:
                case 6:
                    return 0b00001000; // Miércoles
                case 7:
                case 8:
                    return 0b00000100; // Jueves
                case 9:
                case 0:
                    return 0b00000010; // Viernes
                default:
                    return 0;
            }
        }

        // Aumenta en uno el numero de calculos del cliente
        private static void SumarConsulta(string direccionCliente)
        {
            if (consultasPorCliente.ContainsKey(direccionCliente))
            {
                consultasPorCliente[direccionCliente]++;
            }
            else
            {
                consultasPorCliente[direccionCliente] = 1;
            }
        }
    }
}