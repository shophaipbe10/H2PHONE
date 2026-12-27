const token = location.hash.slice(1) || sessionStorage.getItem('h2lab-session') || ''
sessionStorage.setItem('h2lab-session',token)
history.replaceState(null, '', '/')
const $ = s => document.querySelector(s)
const phones = new Map()
let selected = new Set(), drag = null, control = null, closing = false
function error(message) { $('#error').textContent = message }
function endpoint(path) { return `${location.origin.replace('http', 'ws')}${path}?token=${encodeURIComponent(token)}` }
function send(value) {
  if (control?.readyState !== WebSocket.OPEN) throw Error('Kênh điều khiển chưa kết nối')
  if (control.bufferedAmount > 32768) { control.close(); throw Error('Kênh điều khiển bị tồn đọng; đã dừng gesture') }
  control.send(JSON.stringify(value))
}
function cancel() {
  drag = null
  try { send({action:'cancel'}) } catch {}
}
function connectControl() {
  control = new WebSocket(endpoint('/control'))
  control.onopen = () => { $('#connection').textContent = 'Đã nối EXE'; $('#connection').classList.add('ready') }
  control.onmessage = event => { const message = JSON.parse(event.data); if (message.error) { error(message.error); cancel() } }
  control.onclose = () => { drag = null; $('#connection').textContent = 'Đang nối lại…'; $('#connection').classList.remove('ready'); if (!closing) setTimeout(connectControl, 1000) }
}
setInterval(() => { try { send({action:'heartbeat'}) } catch {} }, 500)
function point(event, canvas, clamp = false) {
  const r = canvas.getBoundingClientRect()
  if (!canvas.width || !canvas.height || !r.width || !r.height) return
  const scale = Math.min(r.width / canvas.width, r.height / canvas.height)
  const w = canvas.width * scale, h = canvas.height * scale
  const x = (event.clientX-r.left-(r.width-w)/2)/w, y = (event.clientY-r.top-(r.height-h)/2)/h
  if (!clamp && (x<0 || x>1 || y<0 || y>1)) return
  return [Math.max(0,Math.min(1,x)),Math.max(0,Math.min(1,y))]
}
function touch(phase, p) {
  if (!drag) return
  drag.point = p
  send({action:'touch',targets:drag.targets,touch:{phase,gesture:drag.gesture,sequence:drag.sequence++,x:p[0],y:p[1],rotation:drag.rotation,sampleTimeUs:Math.round(performance.now()*1000)}})
  drag.last = performance.now()
}
function bindInput(canvas, id) {
  canvas.onpointerdown = e => {
    if (!e.isPrimary || e.button !== 0 || drag) return
    if (!$('#live').checked) { error('Bật “Thử kéo XCTest” để thử nghiệm điều khiển'); return }
    const p = point(e, canvas); if (!p || !phones.get(id)?.status.video) return
    const targets = selected.size ? [...selected] : [id]
    if (targets.some(id => !phones.get(id)?.status.control || !phones.get(id)?.status.video)) { error('Một máy được chọn chưa có video và XCTest runner sẵn sàng'); return }
    canvas.setPointerCapture(e.pointerId)
    drag = {gesture:crypto.randomUUID(),sequence:0,targets,point:p,pointer:e.pointerId,canvas,width:canvas.width,height:canvas.height,rotation:phones.get(id).rotation??0,last:0}
    try { touch('down',p); error('') } catch(err) { error(err.message); cancel() }
  }
  canvas.onpointermove = e => {
    if (!drag || drag.canvas!==canvas || drag.pointer!==e.pointerId) return
    if (!(e.buttons&1) || drag.width!==canvas.width || drag.height!==canvas.height) { cancel(); return }
    const p = point(e,canvas,true); if (!p) return
    // Each pointer event is forwarded immediately. BE coalesces only unsent MOVE.
    try { touch('move',p) } catch(err) { error(err.message); cancel() }
  }
  canvas.onpointerup = e => {
    if (!drag || drag.canvas!==canvas || drag.pointer!==e.pointerId) return
    const p = point(e,canvas,true)
    try { if(p) touch('up',p); else cancel() } catch(err) { error(err.message); cancel() }
    drag = null
  }
  canvas.onpointercancel = canvas.onlostpointercapture = () => { if(drag?.canvas===canvas) cancel() }
}
setInterval(() => {
  if (drag && performance.now()-drag.last>=150) {
    try { touch('move',drag.point) } catch(err) { error(err.message); cancel() }
  }
}, 50)
window.addEventListener('blur',cancel)
document.addEventListener('visibilitychange',()=>{if(document.hidden)cancel()})
window.addEventListener('pagehide',()=>{closing=true;cancel();control?.close()})
$('#release').onclick=cancel
$('#live').onchange=cancel
$('#select-all').onclick=()=>{cancel();selected=new Set([...phones].filter(([,p])=>p.status.control&&p.status.video).map(([id])=>id));syncChecks()}
$('#clear').onclick=()=>{cancel();selected.clear();syncChecks()}
function syncChecks(){for(const [id,p] of phones)p.root.querySelector('.select').checked=selected.has(id)}

function videoClient(phone,id) {
  let socket,decoder=null,codec='',waiting=true,closed=false,retry=null,latest=null,paint=0
  const canvas=phone.canvas, ctx=canvas.getContext('2d',{alpha:false})
  function keyframe(){waiting=true;if(socket?.readyState===WebSocket.OPEN)socket.send('keyframe')}
  function output(frame){
    latest?.close();latest=frame
    if(!paint)paint=requestAnimationFrame(()=>{paint=0;const f=latest;latest=null;if(!f)return
      if(canvas.width!==f.displayWidth||canvas.height!==f.displayHeight){if(drag?.canvas===canvas)cancel();canvas.width=f.displayWidth;canvas.height=f.displayHeight}
      ctx.drawImage(f,0,0,canvas.width,canvas.height);f.close();phone.root.querySelector('.placeholder').hidden=true
    })
  }
  function start(){
    if(closed)return
    socket=new WebSocket(endpoint(`/video/${encodeURIComponent(id)}`));socket.binaryType='arraybuffer'
    socket.onopen=keyframe
    socket.onmessage=event=>{
      try{
        const data=new Uint8Array(event.data),view=new DataView(data.buffer)
        if(data.length<25||data[0]!==1)throw Error('Sai protocol video')
        if(drag?.canvas===canvas&&drag.rotation!==data[2])cancel()
        phone.rotation=data[2]
        const key=data[1]===1,payload=data.subarray(20),width=view.getUint32(4),height=view.getUint32(8)
        if(waiting&&!key)return
        let nextCodec=codec
        if(key){
          for(let i=0;i+7<payload.length;i++)if(payload[i]===0&&payload[i+1]===0&&payload[i+2]===0&&payload[i+3]===1&&(payload[i+4]&31)===7){nextCodec='avc1.'+[payload[i+5],payload[i+6],payload[i+7]].map(v=>v.toString(16).padStart(2,'0')).join('');break}
          if(!nextCodec)throw Error('Keyframe thiếu SPS')
        }
        if(!decoder||decoder.state==='closed'||nextCodec!==codec){decoder?.close();codec=nextCodec;decoder=new VideoDecoder({output,error:e=>{phone.root.querySelector('.video-message').textContent=e.message;keyframe()}});decoder.configure({codec,codedWidth:width,codedHeight:height,optimizeForLatency:true,avc:{format:'annexb'}});waiting=true}
        if(decoder.decodeQueueSize>4){decoder.reset();decoder.configure({codec,optimizeForLatency:true,avc:{format:'annexb'}});keyframe();if(!key)return}
        if(key)waiting=false
        decoder.decode(new EncodedVideoChunk({type:key?'key':'delta',timestamp:Number(view.getBigUint64(12)),data:payload}))
      }catch(err){phone.root.querySelector('.video-message').textContent=err.message;keyframe()}
    }
    socket.onclose=()=>{if(!closed)retry=setTimeout(start,1000)}
  }
  if('VideoDecoder'in window)start();else phone.root.querySelector('.video-message').textContent='WebView2 này chưa hỗ trợ WebCodecs H.264'
  return()=>{closed=true;clearTimeout(retry);socket?.close();decoder?.close();latest?.close();cancelAnimationFrame(paint)}
}
async function refresh(){
  try{
    const response=await fetch('/api/devices',{headers:{'x-h2-session':token}})
    if(!response.ok)throw Error(`Không đọc được thiết bị: HTTP ${response.status}`)
    const data=await response.json(),ids=new Set(data.devices.map(d=>d.udid))
    for(const[id,p]of phones)if(!ids.has(id)){cancel();p.stop();p.root.remove();phones.delete(id);selected.delete(id)}
    for(const status of data.devices){
      let p=phones.get(status.udid)
      if(!p){
        const root=$('#phone').content.firstElementChild.cloneNode(true)
        p={root,canvas:root.querySelector('canvas'),status};phones.set(status.udid,p);$('#devices').append(root)
        root.querySelector('strong').textContent=status.udid.slice(-12)
        root.querySelector('strong').title=status.udid
        root.querySelector('.select').onchange=e=>{cancel();if(e.target.checked)selected.add(status.udid);else selected.delete(status.udid)}
        bindInput(p.canvas,status.udid);p.stop=videoClient(p,status.udid)
      }
      p.status=status
      p.root.querySelector('.select').disabled=!status.control||!status.video
      const pill=p.root.querySelector('.video-state');pill.textContent=status.video?'Đang chiếu':'Chờ hình';pill.classList.toggle('ready',status.video)
      p.root.querySelector('.control-state').textContent=status.controlMessage
      p.root.querySelector('.video-message').textContent=status.videoMessage
      p.root.querySelector('.metrics').textContent=`Queue ${(status.queueUs/1000).toFixed(1)} ms · RPC ${(status.rpcUs/1000).toFixed(1)} ms · gộp ${status.coalesced} MOVE · ${status.frames} frames`
    }
    $('#empty').hidden=phones.size>0
    if(drag&&drag.targets.some(id=>!phones.get(id)?.status.control||!phones.get(id)?.status.video))cancel()
    if(data.error)error(data.error)
  }catch(err){error(err.message)}
  if(!closing)setTimeout(refresh,1000)
}
connectControl();refresh()
window.ipc?.postMessage('h2lab-ready')
