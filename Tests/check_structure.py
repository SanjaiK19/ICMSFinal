"""Static structure checks only; NOT a C# build or a runtime test."""
from pathlib import Path
import json, re, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
mvc=root/'InsuranceClaimManagement'; api=root/'InsuranceClaimManagementSystem.API';core=root/'InsuranceClaimManagementSystem.Core'
for p in root.glob('**/*.csproj'): ET.parse(p)
for p in [*mvc.glob('appsettings*.json'),*api.glob('appsettings*.json'),*(root/'Deployment').glob('*.json'),*(root/'InsuranceClaimManagementSystem.Functions').glob('*.json')]:json.loads(p.read_text(encoding='utf-8-sig'))
program=(mvc/'Program.cs').read_text(); assert all(x not in program for x in ['AddDbContext','AddClaimSphereServices','AddIdentity','LocalDocumentStorageService','UseSqlServer'])
assert 'InsuranceClaimManagement\\InsuranceClaimManagement.csproj' not in (api/'InsuranceClaimManagement.API.csproj').read_text()
count=0
for interface in ['Claim','Policy','PolicyType','User','Report','Review']:
    src=(core/'Services/Interfaces'/f'I{interface}Service.cs').read_text(encoding='utf-8-sig'); proxy=(mvc/'ApiClients'/f'{interface}ServiceApiClient.cs').read_text()
    declared=re.findall(r'Task<ServiceResult<.*?>>\s+(\w+)\s*\(',src,re.S); implemented=re.findall(r'Task<ServiceResult<.*?>>\s+(\w+)\s*\(',proxy,re.S)
    assert declared==implemented,(interface,declared,implemented)
    assert f'AddScoped<I{interface}Service, {interface}ServiceApiClient>' in program
    count+=len(declared)
assert count==31,count
assert 'api/auth/login' in (mvc/'Controllers/AccountController.cs').read_text()
assert 'api/auth/me' in (mvc/'ApiClients/ApiCookieEvents.cs').read_text()
assert 'InsuranceClaimManagementSystem.Functions' in (root/'InsuranceClaimManagement.sln').read_text()
assert 'Processing' in (core/'Services/ClaimSubmissionProcessor.cs').read_text()
assert 'SigningKey' not in (api/'appsettings.json').read_text()
print(f'PASS: {count} interface operations represented by MVC API proxies; JSON/XML parse; no MVC database registration; API does not reference MVC; Function included; no configured signing key.')
