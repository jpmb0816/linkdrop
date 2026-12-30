package app.linkdrop;

import java.util.Scanner;

public class Interop {
    public static void main(String[] args) {
        Peer.port=Integer.parseInt(args[0]);
        String code=new Scanner(System.in).nextLine();
        Peer peer=new Peer(code);
        if(!peer.request(peer.addresses,null)) throw new AssertionError("status");
        if(!peer.request(peer.addresses,"https://example.org/android?x=1&y=2")) throw new AssertionError("send");
        java.util.List<String[]> browsers=peer.status(peer.addresses);
        if(browsers==null || browsers.size()!=3 || !String.join("|",browsers.get(1)).equals("brave|Brave|active|"))throw new AssertionError("browsers");
        String key=java.util.UUID.randomUUID().toString();
        String url="https://example.org/android?x=1&y=2";
        if(peer.send(peer.addresses,url,key,"Test phone",false,"")!=202)throw new AssertionError("pending");
        if(peer.send(peer.addresses,url,key,"Test phone",true,"brave")!=202)throw new AssertionError("approval");
        Peer wrong=new Peer(code.replace(peer.pin,"0".repeat(64)));
        if(wrong.request(peer.addresses,null)) throw new AssertionError("wrong certificate accepted");
    }
}
