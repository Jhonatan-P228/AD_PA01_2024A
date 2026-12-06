using System;
using System.Text;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using Protocolo;

namespace Servidor
{
    // Servidor TCP que atiende a cada cliente en un hilo distinto
    class Servidor
    {
        // Objeto que espera las conexiones entrantes
        private static TcpListener escuchador;

        // Punto de entrada: abre el puerto y acepta clientes
        static void Main(string[] args)
        {
            try
            {
                // Escucha en el puerto 8080 en todas las tarjetas de red
                escuchador = new TcpListener(IPAddress.Any, 8080);
                escuchador.Start();
                Console.WriteLine("Servidor inició en el puerto 8080...");

                // Repite para aceptar un cliente tras otro
                while (true)
                {
                    // Se queda esperando hasta que llegue un cliente
                    TcpClient cliente = escuchador.AcceptTcpClient();
                    Console.WriteLine("Cliente conectado, puerto: {0}", cliente.Client.RemoteEndPoint.ToString());
                    // Un hilo propio atiende a ese cliente
                    Thread hiloCliente = new Thread(ManipuladorCliente);
                    hiloCliente.Start(cliente);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al iniciar el servidor: " +
                    ex.Message);
            }
            finally
            {
                // Libera el puerto al terminar
                escuchador?.Stop();
            }
        }

        // Atiende a un cliente: lee sus pedidos y le devuelve respuestas
        private static void ManipuladorCliente(object obj)
        {
            TcpClient cliente = (TcpClient)obj;
            NetworkStream flujo = null;
            try
            {
                flujo = cliente.GetStream();
                byte[] bufferTx;
                byte[] bufferRx = new byte[1024];
                int bytesRx;

                // Sigue leyendo mientras el cliente no cierre la conexion
                while ((bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length)) > 0)
                {
                    // Pasa los bytes a texto y arma el pedido
                    string mensajeRx =
                        Encoding.UTF8.GetString(bufferRx, 0, bytesRx);
                    Pedido pedido = Pedido.Procesar(mensajeRx);
                    Console.WriteLine("Se recibio: " + pedido);

                    // La clase Protocolo decide la respuesta
                    string direccionCliente =
                        cliente.Client.RemoteEndPoint.ToString();
                    Respuesta respuesta = Protocolo.Protocolo.ResolverPedido(pedido, direccionCliente);
                    Console.WriteLine("Se envió: " + respuesta);

                    // Manda la respuesta de vuelta al cliente
                    bufferTx = Encoding.UTF8.GetBytes(respuesta.ToString());
                    flujo.Write(bufferTx, 0, bufferTx.Length);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error al manejar el cliente: " + ex.Message);
            }
            finally
            {
                // Cierra la conexion con este cliente
                flujo?.Close();
                cliente?.Close();
            }
        }

    }
}