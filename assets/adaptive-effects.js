// Probe an isolated context. Never reserve the player's drawing surface or inspect vendor strings.
function probeEffects() {
 if (typeof WebAssembly !== 'object' || typeof WebAssembly.instantiate !== 'function') return {unsupported:'wasm'}
 let gl
 function context(strict) {
  try {
   const candidate=document.createElement('canvas').getContext('webgl2',{failIfMajorPerformanceCaveat:strict})
   return candidate && !candidate.isContextLost() ? candidate : null
  } catch { return null }
 }
 try {
  gl=context(true)
  const caveat=!gl
  if (!gl) gl=context(false)
  if (!gl) return {unsupported:'webgl2'}
  if (caveat) return {low:'caveat'}
  const link=navigator.connection
  if (link?.saveData) return {low:'save-data'}
  if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return {low:'motion'}
  const limited=x=>x>0 && x<=2
  if (limited(navigator.deviceMemory) || limited(navigator.hardwareConcurrency)) return {low:'device'}
  if (!(gl.getParameter(gl.MAX_TEXTURE_SIZE)>=8192 && gl.getParameter(gl.MAX_VERTEX_TEXTURE_IMAGE_UNITS)>=4 &&
        gl.getShaderPrecisionFormat(gl.FRAGMENT_SHADER,gl.HIGH_FLOAT)?.precision>=16)) return {low:'gpu'}
  if (!globalThis.crypto?.subtle || typeof AbortController!=='function' || typeof TextDecoder!=='function') return {low:'integrity'}
  return {}
 } catch { return {low:'probe'} }
 finally { try { gl?.getExtension('WEBGL_lose_context')?.loseContext() } catch {} }
}

function configureEffects(profile, probe, status) {
 let pending=false, content=''
 const enabled=!!profile && !probe.low && !probe.unsupported
 status.fxHint=probe.low || probe.unsupported || (enabled?'eligible':'legacy')
 status.fxFetch='none'
 // Unity requests this once after checking its active context and the game's saved preference.
 return {
  get hint() {
   // Connection estimates can describe a previous tab. Measure this startup's two binaries.
   if (!enabled) return 0
   const slow=performance.getEntriesByType('resource').some(entry=>
    entry.duration>=16000 && entry.transferSize>0 &&
    ['wasm.gz','data.gz'].some(role=>entry.name===new URL(current.urls[role],location.href).href))
   if (slow) status.fxHint='network'
   return slow?0:1
  },
  state:0,
  take() { const once=content; content=''; return once },
  async request() {
   if (pending || this.state) return
   if (!enabled || !/^[0-9a-f]{64}$/.test(profile.sha256) || profile.url!=='fx-'+profile.sha256.slice(0,18)+'.json' ||
       !Number.isInteger(profile.bytes) || profile.bytes<1 || profile.bytes>32768) {
    this.state=-1; status.fxFetch='skipped'; return
   }
   pending=true
   let timer
   try {
    const controller=new AbortController()
    status.fxFetch='pending'
    timer=setTimeout(()=>{
     this.state=-1; status.fxFetch='timeout'; controller.abort()
    },1800)
    const res=await fetch(new URL(profile.url, location.href),{mode:'same-origin',redirect:'error',credentials:'omit',signal:controller.signal})
    if (!res.ok || !res.body) throw Error('response')
    const reader=res.body.getReader(), data=new Uint8Array(profile.bytes)
    let offset=0
    for (;;) {
     const chunk=await reader.read()
     if (chunk.done) break
     if (offset+chunk.value.length>data.length) { controller.abort(); throw Error('length') }
     data.set(chunk.value,offset);offset+=chunk.value.length
    }
    if (offset!==data.length) throw Error('length')
    const digest=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',data)),x=>x.toString(16).padStart(2,'0')).join('')
    if (digest!==profile.sha256) throw Error('digest')
    if (this.state!==0) return
    content=new TextDecoder('utf-8',{fatal:true}).decode(data)
    status.fxBytes=offset;status.fxFetch='verified';this.state=1
   } catch (error) {
    if (!this.state) { this.state=-1; status.fxFetch=['length','digest','response'].includes(error.message)?error.message:'unavailable' }
   } finally { clearTimeout(timer) }
  }
 }
}

function graphicsNotice(reason) {
 const status=document.body.dataset, lost=reason==='context-lost'
 status.fx='unsupported';status.fxReason=reason;delete status.ready
 $('load').hidden=false
 $('load').setAttribute('role','alert')
 $('canvas').inert=true
 $('progress').hidden=true
 $('notice').hidden=true
 $('state').textContent=lost?'图形连接已中断':reason==='wasm'?'浏览器未启用 WebAssembly':'此浏览器未能启动 WebGL 2'
 $('mode').textContent=lost?'重新加载后请先核对游戏记录。':'请更新浏览器并启用硬件加速后重试。'
 $('estimate').hidden=true
 if (!$('retry')) {
  const button=document.createElement('button')
  button.id='retry';button.type='button';button.className='gold';button.textContent='重新加载'
  button.onclick=()=>location.reload()
  $('load').append(button)
 }
}
