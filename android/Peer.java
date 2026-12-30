package app.linkdrop;

import java.io.*;
import java.net.*;
import java.security.*;
import java.security.cert.*;
import java.util.*;
import javax.net.ssl.*;
import static java.nio.charset.StandardCharsets.UTF_8;

final class Peer {
    final String name, pin, token, addresses;
    volatile String online;
    static int port=47321;
    // Each entry is id, name, state (active, open or closed) and "default" or empty.
    List<String[]> browsers=Collections.emptyList();

    Peer(String code) {
        String[] f=code.split("\\|",-1);
        if(f.length!=5 || !f[0].equals("LD1") || !f[2].matches("[A-F0-9]{64}") ||
           !f[3].matches("[A-F0-9]{64}") || f[4].length()>64 || f[1].length()>160)
            throw new IllegalArgumentException();
        addresses=f[1]; pin=f[2]; token=f[3]; name=f[4];
    }

    // Authenticate before writing any credential or shared content.
    boolean request(String ip,String url) {
        return exchange(ip,url,"",null)==200;
    }
    // Null means the PC did not answer. Older Windows versions send no browsers.
    List<String[]> status(String ip) {
        StringBuilder body=new StringBuilder();
        if(exchange(ip,null,"",body)!=200)return null;
        List<String[]> found=new ArrayList<>();
        for(String line:body.toString().split("\n")){
            String[] f=line.trim().split("\\|",-1);
            if(f.length==4 && f[0].matches("[a-z]{1,16}") && f[1].matches("[a-zA-Z0-9 ]{1,24}") &&
               f[2].matches("active|open|closed") && found.size()<8)found.add(f);
        }
        return found;
    }
    int send(String ip,String url,String key,String model,boolean instant,String target){
        String name=model.replaceAll("[^a-zA-Z0-9 ._-]","");
        return exchange(ip,url,"X-Linkdrop-Phone: "+UUID.fromString(key)+"\r\nX-Linkdrop-Name: "+
            name.substring(0,Math.min(40,name.length()))+"\r\nX-Linkdrop-Mode: "+(instant?"open":"pending")+"\r\nX-Linkdrop-Target: "+target.replaceAll("[^a-z]","")+"\r\n",null);
    }
    private int exchange(String ip,String url,String extra,StringBuilder body) {
        if(ip==null || !ip.matches("(\\d{1,3}\\.){3}\\d{1,3}")) return 0;
        try(Socket socket=new Socket()) {
            socket.connect(new InetSocketAddress(ip,port),1500);
            socket.setSoTimeout(3500);
            SSLContext context=SSLContext.getInstance("TLS");
            context.init(null,new TrustManager[]{new X509TrustManager(){
                public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
                public void checkClientTrusted(X509Certificate[] chain,String auth) throws CertificateException {throw new CertificateException();}
                public void checkServerTrusted(X509Certificate[] chain,String auth) throws CertificateException {
                    try {
                        StringBuilder hash=new StringBuilder();
                        for(byte b:MessageDigest.getInstance("SHA-256").digest(chain[0].getEncoded()))
                            hash.append(String.format(Locale.US,"%02X",b & 255));
                        if(!pin.equals(hash.toString())) throw new CertificateException();
                    } catch(NoSuchAlgorithmException e){throw new CertificateException(e);}
                }
            }},null);
            try(SSLSocket ssl=(SSLSocket)context.getSocketFactory().createSocket(socket,ip,port,true)) {
                ssl.setSoTimeout(3500);
                ssl.startHandshake();
                String header=(url==null?"GET /status":"POST /send")+" HTTP/1.1\r\nHost: "+ip+
                    ":"+port+"\r\nAuthorization: Bearer "+token+"\r\n"+extra+"Connection: close\r\nContent-Length: "+
                    (url==null?0:url.getBytes(UTF_8).length)+"\r\n\r\n";
                ssl.getOutputStream().write((header+(url==null?"":url)).getBytes(UTF_8));
                BufferedReader reader=new BufferedReader(new InputStreamReader(ssl.getInputStream(),UTF_8));
                String status=reader.readLine();
                if(body!=null){
                    String line;
                    do line=reader.readLine(); while(line!=null && !line.isEmpty());
                    for(int c;body.length()<2048 && (c=reader.read())>=0;)body.append((char)c);
                }
                return status!=null && status.startsWith("HTTP/1.1 ")?Integer.parseInt(status.substring(9,12)):0;
            }
        } catch(Exception ignored){return 0;}
    }

    static Map<String,String> discover(Map<String,String> names) {
        Map<String,String> found=new HashMap<>();
        try(DatagramSocket socket=new DatagramSocket()){
            socket.setBroadcast(true);
            socket.setSoTimeout(450);
            byte[] query="LD1?".getBytes(UTF_8);
            socket.send(new DatagramPacket(query,query.length,InetAddress.getByName("255.255.255.255"),47321));
            long end=System.nanoTime()+500000000L;
            while(System.nanoTime()<end) {
                DatagramPacket packet=new DatagramPacket(new byte[200],200);
                socket.receive(packet);
                String[] fields=new String(packet.getData(),0,packet.getLength(),UTF_8).split("\\|");
                if(fields.length==3 && fields[0].equals("LD1") && fields[1].matches("[0-9A-F]{64}") && found.size()<32) {
                    found.put(fields[1],packet.getAddress().getHostAddress());
                    names.put(fields[1],fields[2].replaceAll("[^a-zA-Z0-9_.-]",""));
                }
            }
        } catch(IOException ignored){}
        return found;
    }
}
