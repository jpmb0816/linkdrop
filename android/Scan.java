package app.linkdrop;

import android.app.*;
import android.content.Intent;
import android.hardware.Camera;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import com.google.zxing.*;
import com.google.zxing.common.HybridBinarizer;
import com.google.zxing.qrcode.QRCodeReader;

@SuppressWarnings("deprecation")
public class Scan extends Activity implements SurfaceHolder.Callback {
    private Camera camera;

    public void onCreate(Bundle state) {
        super.onCreate(state);
        FrameLayout frame=new FrameLayout(this);
        SurfaceView preview=new SurfaceView(this);
        preview.getHolder().addCallback(this);
        frame.addView(preview);
        TextView hint=new TextView(this);
        hint.setText("Scan the QR code in Linkdrop on Windows");
        hint.setGravity(Gravity.CENTER);
        hint.setPadding(24,90,24,36);
        hint.setBackgroundColor(0xAA151425);
        hint.setTextColor(-1);
        hint.setTextSize(17);
        frame.addView(hint,new FrameLayout.LayoutParams(-1,-2));
        setContentView(frame);
    }

    public void surfaceCreated(SurfaceHolder holder){
        try {
            camera=Camera.open();
            Camera.Parameters params=camera.getParameters();
            if(params.getSupportedFocusModes().contains("continuous-picture")) {
                params.setFocusMode("continuous-picture");
                camera.setParameters(params);
            }
            camera.setDisplayOrientation(90);
            camera.setPreviewDisplay(holder);
            camera.setPreviewCallback((bytes,c)->{
                if(isFinishing() || bytes==null) return;
                Camera.Size s=c.getParameters().getPreviewSize();
                try {
                    BinaryBitmap bitmap=new BinaryBitmap(new HybridBinarizer(
                        new PlanarYUVLuminanceSource(bytes,s.width,s.height,0,0,s.width,s.height,false)));
                    String code=new QRCodeReader().decode(bitmap).getText();
                    new Peer(code);
                    setResult(RESULT_OK,new Intent().putExtra("code",code));
                    finish();
                } catch(ReaderException | IllegalArgumentException ignored){}
            });
            camera.startPreview();
        } catch(Exception e){
            Toast.makeText(this,"Camera unavailable",Toast.LENGTH_LONG).show();
            finish();
        }
    }
    public void surfaceChanged(SurfaceHolder h,int f,int w,int height){}
    public void surfaceDestroyed(SurfaceHolder h){
        if(camera!=null){camera.setPreviewCallback(null);camera.release();camera=null;}
    }
}
