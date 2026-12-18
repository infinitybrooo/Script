namespace CheatGuys.Script.Core;

public enum StudioSync { Unknown, Offline, Waiting, Confirmed, Conflict, Rejected }
public enum DriveSync { Unknown, Editable, Pair, Pending, Uploading, Conflict }
public enum DeviceSync { Missing, Saved, Unsaved }

// A receipt describes a past publication. It cannot prove that today's draft
// has reached either the collaboration room or Drive.
public sealed record SyncDiagnostics(DeviceSync Device, StudioSync Studio, DriveSync Drive,
    DateTimeOffset? LocalWrite, DateTimeOffset? Published, bool Editable, bool Word,
    int Attempts, DateTimeOffset? RetryAt, DriveHold Hold = DriveHold.None)
{
    public static StudioSync Collaboration(bool open,bool ready,bool pending,bool conflict,bool rejected)=>
        !open?StudioSync.Unknown:conflict?StudioSync.Conflict:rejected?StudioSync.Rejected:
        !ready?StudioSync.Offline:pending?StudioSync.Waiting:StudioSync.Confirmed;

    public static SyncDiagnostics Inspect(string path, bool dirty, StudioSync studio, DriveSaveState? active,
        string? cgs, string? word, long updated, PendingDriveJob? job)
    {
        var exists=File.Exists(path);
        var device=dirty?DeviceSync.Unsaved:exists?DeviceSync.Saved:DeviceSync.Missing;
        if(dirty && studio==StudioSync.Confirmed)studio=StudioSync.Waiting;
        var editable=!string.IsNullOrWhiteSpace(cgs);
        var pair=editable&&!string.IsNullOrWhiteSpace(word);
        DateTimeOffset? published=editable && updated is >0 and <=253402300799
            ?DateTimeOffset.FromUnixTimeSeconds(updated):null;
        var pending=dirty||File.Exists(path+".pending")||active?.Pending==true;
        var drive=File.Exists(path+".conflict")?DriveSync.Conflict:
            active?.Busy==true?DriveSync.Uploading:pending?DriveSync.Pending:
            pair?DriveSync.Pair:editable?DriveSync.Editable:DriveSync.Unknown;
        var retry=active?.RetryAt??job?.RetryAt??default;var hold=active is {Hold:not DriveHold.None} open?open.Hold:job?.Hold??DriveHold.None;
        return new(device,studio,drive,exists?File.GetLastWriteTimeUtc(path):null,published,editable,pair,
            pending?job?.Attempts??0:0,drive==DriveSync.Pending&&retry>DateTimeOffset.UtcNow&&hold!=DriveHold.Person?retry:null,
            pending?hold:DriveHold.None);
    }

    public bool NeedsReview=>Device!=DeviceSync.Saved || Studio is StudioSync.Conflict or StudioSync.Rejected or StudioSync.Waiting ||
        Drive is not DriveSync.Pair;
    static string Time(DateTimeOffset? value)=>value is {} at?" · "+at.LocalDateTime.ToString("dd/MM HH:mm:ss"):"";
    public string Details(){
        var local=Device switch {DeviceSync.Unsaved=>"cambios sin guardar",DeviceSync.Missing=>"copia no disponible",_=>"guardado"};
        var shared=Studio switch {
            StudioSync.Confirmed=>"confirmado",StudioSync.Waiting=>"confirmación pendiente",
            StudioSync.Conflict=>"conflicto por revisar",StudioSync.Rejected=>"envío rechazado",
            StudioSync.Offline=>"sin conexión",_=>"sin comprobación en vivo"};
        var published=Word?"CGS y Word":Editable?"CGS · Word pendiente":"sin recibo";
        var status=Drive switch {
            DriveSync.Conflict=>"conflicto por revisar",DriveSync.Pending=>"subida pendiente",
            DriveSync.Uploading=>"publicando…",_=>""};
        return $"En este dispositivo · {local}{Time(LocalWrite)}\nEstudio · {shared}\n"+
            (status==""?"":$"Drive · {status}\n")+$"Último registro en Drive · {published}{Time(Published)}"+
            (Hold==DriveHold.Person?"\nDrive · requiere tu revisión":Hold==DriveHold.Session?"\nDrive · esperando inicio de sesión":"")+
            (RetryAt==null?"":"\nPróximo reintento"+Time(RetryAt));
    }

    public static string Catalog(int? count,bool pending,StudioProject? cast){
        var scripts=count==null?"Catálogo por descargar":count==0?"Sin guiones en el catálogo remoto":count==1?"1 guion":$"{count} guiones";
        var profiles=cast?.RemoteCharactersLoaded==true?cast.Characters.Count(CharacterHierarchy.HasDossier):(int?)null;
        var people=profiles==null?"Fichas por descargar":profiles==1?"1 ficha":$"{profiles} fichas";
        if(count==0&&profiles==0&&!pending&&cast?.CharacterDrafts.Count==0)scripts="Producción vacía";
        return scripts+(pending?" · descarga pendiente":"")+" · "+people+
            (cast?.CharacterDrafts.Count>0?$" · {cast.CharacterDrafts.Count} borradores de ficha":"");
    }

    // Allow-list only. No titles, filenames, free-form server errors, owner IDs or document contents.
    public string Report(Version version,DateTimeOffset observed,Guid operation)=>
        $"IS-SYNC/1 {version} {observed:O} {operation:N} device={Device} studio={Studio} drive={Drive} cgs={Editable} word={Word} attempts={Attempts}";
}
