"""Run against an isolated test database, never against real insurance records.
Python 3 standard library only; certificates are verified. Mutations leave test records.
"""
import argparse, datetime, json, os, time, urllib.error, urllib.parse, urllib.request, uuid
p=argparse.ArgumentParser(); p.add_argument('--mutate', action='store_true'); p.add_argument('--azure', action='store_true'); args=p.parse_args()
base=os.environ.get('CLAIMSPHERE_API_URL','https://localhost:7115').rstrip('/')
assert base.startswith('https://'), 'HTTPS required'
def req(method,path,body=None,token=None,expect=(200,),content_type='application/json'):
    headers={'Accept':'application/json'}
    if token: headers['Authorization']='Bearer '+token
    if body is not None: headers['Content-Type']=content_type
    data=body if isinstance(body,bytes) else json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(urllib.request.Request(base+path,data=data,headers=headers,method=method),timeout=60) as r:
            status, raw=r.status,r.read()
    except urllib.error.HTTPError as e: status,raw=e.code,e.read()
    assert status in expect, f'{method} {path.split("?")[0]}: expected {expect}, got {status}'
    if not raw:return None
    try:return json.loads(raw)
    except ValueError:return raw
def login(email,password):return req('POST','/api/auth/login',{'email':email,'password':password})['accessToken']
req('GET','/api/claims',expect=(401,))
req('GET','/api/claims',token='invalid.token.value',expect=(401,))
a=login(os.environ['CLAIMSPHERE_ADMIN_EMAIL'],os.environ['CLAIMSPHERE_ADMIN_PASSWORD'])
assert 'ClaimsAdmin' in req('GET','/api/auth/me',token=a)['roles']
req('GET','/api/reports/dashboard',token=a);req('GET','/api/policies',token=a);req('GET','/api/policytypes',token=a);req('GET','/api/users',token=a)
print('PASS: JWT authentication, unauthorized rejection, administrator reads')
if not args.mutate: exit()
assert os.environ.get('CLAIMSPHERE_ALLOW_TEST_MUTATIONS')=='YES', 'Explicitly opt in to test database mutations'
suffix=uuid.uuid4().hex[:10]; password='Aa1!'+uuid.uuid4().hex
holder=req('POST','/api/users',{'fullName':'Smoke Test Holder','email':f'holder-{suffix}@claimsphere.example','password':password,'role':'Policyholder'},a,(201,))
reviewer=req('POST','/api/users',{'fullName':'Smoke Test Reviewer','email':f'reviewer-{suffix}@claimsphere.example','password':password,'role':'Reviewer'},a,(201,))
other=req('POST','/api/users',{'fullName':'Smoke Test Other','email':f'other-{suffix}@claimsphere.example','password':password,'role':'Policyholder'},a,(201,))
h=login(holder['email'],password);r=login(reviewer['email'],password);o=login(other['email'],password)
req('GET','/api/users',token=h,expect=(403,))
t=req('POST','/api/policytypes',{'name':'Smoke '+suffix,'description':'Test type','isActive':True},a,(201,))
tid=t['policyTypeId']; req('PUT',f'/api/policytypes/{tid}',{'name':'Smoke '+suffix,'description':'Updated','isActive':True},a)
today=datetime.date.today(); policy_data={'policyNumber':'SMOKE-'+suffix,'policyTypeId':tid,'policyholderId':holder['id'],'startDate':str(today-datetime.timedelta(days=10)),'endDate':str(today+datetime.timedelta(days=30)),'coverageLimit':20000}
pol=req('POST','/api/policies',policy_data,a,(201,));pid=pol['policyId']; assert any(x['policyId']==pid for x in req('GET','/api/policies',token=h))
req('GET',f'/api/policies/{pid}',token=o,expect=(404,403))
claim_data={'policyId':pid,'claimReference':'SMOKE-'+suffix,'incidentDate':str(today-datetime.timedelta(days=1)),'description':'Test only','claimAmount':5000}
claim=req('POST','/api/claims',claim_data,h,(201,));cid=claim['claimId']; path=f'/api/claims/{cid}'
req('GET',path,token=o,expect=(404,403))
update={**claim_data,'description':'Updated test only','rowVersion':claim['rowVersion']}
claim=req('PUT',path,update,h);req('PUT',path,update,h,(409,))
b='----claimsphere'+uuid.uuid4().hex; evidence=b'%PDF-1.4\n% fictional smoke test only\n%%EOF\n'
form=(f'--{b}\r\nContent-Disposition: form-data; name="RowVersion"\r\n\r\n{claim["rowVersion"]}\r\n--{b}\r\nContent-Disposition: form-data; name="File"; filename="test.pdf"\r\nContent-Type: application/pdf\r\n\r\n').encode()+evidence+f'\r\n--{b}--\r\n'.encode()
claim=req('POST',path+'/documents',form,h,content_type='multipart/form-data; boundary='+b);did=claim['documents'][-1]['claimDocumentId']
assert req('GET',path+f'/documents/{did}',token=h)==evidence
req('GET',path+f'/documents/{did}',token=o,expect=(404,403))
claim=req('POST',path+'/submit',{'rowVersion':claim['rowVersion']},h)
if args.azure:
    for i in range(36):
        claim=req('GET',path,token=h)
        if claim['status']!='Processing':break
        time.sleep(5)
assert claim['status']=='PendingReview', claim['status']
req('POST',f'/api/claim-administration/{cid}/assign',{'reviewerId':reviewer['id'],'rowVersion':claim['rowVersion']},a,(204,))
claim=req('GET',path,token=r)
req('POST',f'/api/reviews/{cid}',{'action':1,'remarks':'Test review','documentsVerified':True,'rowVersion':claim['rowVersion']},r,(204,))
claim=req('GET',path,token=a)
req('POST',f'/api/claim-administration/{cid}/decision',{'approve':True,'approvedAmount':5000,'reason':'Test approval','rowVersion':claim['rowVersion']},a,(204,))
assert req('GET',path,token=h)['status']=='Approved'
assert req('GET',f'/api/policies/{pid}',token=h)['remainingLimit']==15000
req('PUT',f'/api/users/{holder["id"]}/status',{'isActive':False},a)
req('GET','/api/auth/me',token=h,expect=(401,))
print('PASS: user/policy/type/claim CRUD, ownership, row version, evidence, submission, review, approval, remaining limit, deactivation. Test data retained.')
