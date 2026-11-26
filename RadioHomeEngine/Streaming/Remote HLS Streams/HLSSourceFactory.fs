namespace RadioHomeEngine

open System.IO
open System.Net
open System.Net.Http
open System.Threading

module private HLSSourceFactory =
    let handler = new HttpClientHandler()
    handler.AutomaticDecompression <- DecompressionMethods.GZip ||| DecompressionMethods.Deflate

    let client = new HttpClient(handler)

/// A media source that proxies an unencrypted HLS stream.
type HLSSourceFactory(name: string, url: string, programInformationSource: IProgramInformationSource option) =
    inherit AbstractHLSSourceFactory()

    override _.ChannelInformation = {
        ChannelName = name
        ChannelDescriptions = []
    }

    override _.ProgramInformationSource =
        programInformationSource
        |> Option.defaultWith (fun () -> {
            new IProgramInformationSource with
                member _.GetCurrentProgramInformationAsync(_) = task {
                    return {
                        ChannelName = name
                        Program = Program name
                    }
                }
        })

    override _.DecryptSegmentAsync(segment, data) = task {
        match segment.encryption with
        | Clear -> return data
        | x -> return failwithf "Unsupported encryption type %A" x
    }

    override _.GetFileAsync(uri, cancellationToken) = task {
        use! finalResponse = HLSSourceFactory.client.GetAsync(
            uri,
            cancellationToken)

        use! stream = finalResponse.EnsureSuccessStatusCode().Content.ReadAsStreamAsync(cancellationToken)

        use ms = new MemoryStream()
        do! stream.CopyToAsync(ms)
        let data = ms.ToArray()

        return data
    }

    override _.GetPlaylistUriAsync() = task {
        use! finalResponse = HLSSourceFactory.client.SendAsync(
            new HttpRequestMessage(HttpMethod.Head, url),
            CancellationToken.None)

        return finalResponse.RequestMessage.RequestUri
    }

    override _.GetTextFileAsync(uri, cancellationToken) = task {
        use! finalResponse = HLSSourceFactory.client.GetAsync(
            uri,
            cancellationToken)

        let! text = finalResponse.EnsureSuccessStatusCode().Content.ReadAsStringAsync(cancellationToken)

        return text
    }
